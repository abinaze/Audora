using System.Diagnostics;
using System.Globalization;
using Audora.Core.Audio;
using Audora.Core.Devices;
using Audora.Core.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Audora.Cli;

/// <summary>
/// The Quality check. It plays quiet pink noise on the Windows default output, lets Audora copy it to another device, records
/// both with loopback, and compares them: loudness, tone, gaps and timing. It shows whether Audora passes the sound on cleanly.
/// It cannot hear what happens after Windows (the device, its driver or Bluetooth). It never changes a volume.
/// </summary>
internal static class FidelityCommand
{
    private const double NoiseSeconds = 12;
    private const float NoiseLevel = 0.05f;

    public static int Run(DeviceEnumerator devices, string[] args, bool allowLoud)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: Audora.Cli fidelity <name of the device to check> [--ok]");
            Console.WriteLine("  Plays quiet noise on the Windows default output for 12 seconds, lets Audora copy it to that device,");
            Console.WriteLine("  and compares the copy with the original. Close Audora first, and pause other sound.");
            Console.WriteLine("  Both devices should be at a Windows volume of 50% or less.");
            return 1;
        }

        if (Process.GetProcessesByName("Audora").Length > 0)
        {
            Console.WriteLine("Audora is running. Close it first, so the test is not copied twice.");
            return 1;
        }

        var active = devices.GetActiveRenderDevices().ToList();
        var source = active.FirstOrDefault(d => d.IsDefault);
        if (source is null)
        {
            Console.WriteLine("There is no active default output.");
            return 1;
        }

        if (source.Name.Contains(args[0], StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine($"{source.Name} is the Windows default, so Windows plays it directly and Audora does not touch it.");
            Console.WriteLine("Make another device the default first, then check this one. For example: Audora.Cli setdefault \"Speakers\"");
            return 1;
        }

        var matches = active.Where(d => !d.IsDefault && d.Name.Contains(args[0], StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count != 1)
        {
            Console.WriteLine(matches.Count == 0
                ? $"No other active output matches \"{args[0]}\". Pick one of these:"
                : "More than one output matches. Use more of the name:");
            foreach (var device in active.Where(d => !d.IsDefault))
            {
                Console.WriteLine($"  {device.Name}");
            }

            return 1;
        }

        var target = matches[0];
        if (!VolumesAreSafe(source, target, allowLoud))
        {
            return 1;
        }

        using var enumerator = new MMDeviceEnumerator();
        using var sourceDevice = enumerator.GetDevice(source.Id);
        using var targetDevice = enumerator.GetDevice(target.Id);
        using var engine = new MirrorEngine();

        Recorder original;
        Recorder copy;
        try
        {
            original = new Recorder(sourceDevice);
            copy = new Recorder(targetDevice);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Could not listen to the devices: {ex.Message}");
            return 1;
        }

        using (original)
        using (copy)
        {
            Console.WriteLine($"Original: {source.Name} ({original.SampleRate} Hz)");
            Console.WriteLine($"Copy    : {target.Name} ({copy.SampleRate} Hz)");
            Console.WriteLine($"Playing quiet noise for {NoiseSeconds:0} seconds. Press Ctrl+C to stop at once.");

            engine.Start(source.Id);
            engine.AddOutput(target.Id, target.Name);
            copy.Start();
            original.Start();
            Thread.Sleep(600);

            var finished = new ManualResetEventSlim();
            using var output = new WasapiOut(sourceDevice, AudioClientShareMode.Shared, true, 100);
            var generator = new SignalGenerator(original.SampleRate, 2) { Type = SignalGeneratorType.Pink, Gain = NoiseLevel };
            var limited = new OffsetSampleProvider(generator) { Take = TimeSpan.FromSeconds(NoiseSeconds) };
            output.Init(limited.ToWaveProvider());
            output.PlaybackStopped += (_, _) => finished.Set();
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                finished.Set();
            };

            output.Play();
            finished.Wait(TimeSpan.FromSeconds(NoiseSeconds + 5));
            output.Stop();
            Thread.Sleep(800);

            var reference = original.Stop();
            var estimate = copy.Stop();
            if (copy.SampleRate != original.SampleRate)
            {
                Console.WriteLine($"The devices use different sample rates, so the copy was converted from {copy.SampleRate} to {original.SampleRate} Hz for the comparison.");
                estimate = ConvertRate(estimate, copy.SampleRate, original.SampleRate);
            }

            var report = FidelityAnalysis.Compare(reference, estimate, original.SampleRate);
            Console.WriteLine();
            foreach (var line in FidelityText.Describe(report))
            {
                Console.WriteLine(line);
            }

            if (report.Enough)
            {
                Console.WriteLine();
                Console.WriteLine(
                    $"RESULT device=\"{target.Name}\" level={Show(report.LevelDifferenceDb)} similarity={Show(report.SimilarityDb)} " +
                    $"gaps={report.Gaps} gapms={Show(report.GapMilliseconds)} drift={Show(report.DriftMilliseconds)} over={Show(report.DriftSeconds)} " +
                    $"rates={original.SampleRate}/{copy.SampleRate} bands=" +
                    string.Join(',', report.Bands.Select(b => $"{b.Label.Replace(" ", string.Empty)}:{Show(b.DifferenceDb)}")));
            }
        }

        return 0;
    }

    private static bool VolumesAreSafe(AudioDeviceInfo source, AudioDeviceInfo target, bool allowLoud)
    {
        using var player = new SoundCheckPlayer();
        foreach (var device in new[] { source, target })
        {
            switch (SoundCheckGuard.Decide(player.ReadWindowsVolume(device.Id), allowLoud))
            {
                case GuardDecision.Muted:
                    Console.WriteLine($"{device.Name} is muted in Windows. Unmute it and try again.");
                    return false;
                case GuardDecision.TooLoud:
                    Console.WriteLine($"The Windows volume of {device.Name} is above 80%. Lower it first. Audora never changes your volume.");
                    return false;
                case GuardDecision.Loud:
                    Console.WriteLine($"The Windows volume of {device.Name} is above 50%. Lower it, or add --ok to play anyway.");
                    return false;
            }
        }

        return true;
    }

    private static float[] ConvertRate(float[] mono, int fromRate, int toRate)
    {
        var resampler = new WdlResamplingSampleProvider(new FloatSource(mono, fromRate), toRate);
        var result = new List<float>(mono.Length * toRate / fromRate + 1024);
        var block = new float[4096];
        int read;
        while ((read = resampler.Read(block, 0, block.Length)) > 0)
        {
            for (var i = 0; i < read; i++)
            {
                result.Add(block[i]);
            }
        }

        return result.ToArray();
    }

    private static string Show(double value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>Plays a mono recording held in memory.</summary>
    private sealed class FloatSource : ISampleProvider
    {
        private readonly float[] _samples;
        private int _position;

        public FloatSource(float[] samples, int sampleRate)
        {
            _samples = samples;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);
        }

        public WaveFormat WaveFormat { get; }

        public int Read(float[] buffer, int offset, int count)
        {
            var n = Math.Min(count, _samples.Length - _position);
            Array.Copy(_samples, _position, buffer, offset, n);
            _position += n;
            return n;
        }
    }

    /// <summary>Records what a device plays (loopback) as one channel of 32-bit float sound.</summary>
    private sealed class Recorder : IDisposable
    {
        private readonly WasapiLoopbackCapture _capture;
        private readonly int _channels;
        private readonly List<float> _mono = new();
        private readonly object _gate = new();

        public Recorder(MMDevice device)
        {
            _capture = new WasapiLoopbackCapture(device);
            var format = _capture.WaveFormat;
            if (format.BitsPerSample != 32)
            {
                _capture.Dispose();
                throw new InvalidOperationException("The device does not give 32-bit sound.");
            }

            SampleRate = format.SampleRate;
            _channels = format.Channels;
            _capture.DataAvailable += OnData;
        }

        public int SampleRate { get; }

        public void Start() => _capture.StartRecording();

        public float[] Stop()
        {
            _capture.StopRecording();
            lock (_gate)
            {
                return _mono.ToArray();
            }
        }

        public void Dispose() => _capture.Dispose();

        private void OnData(object? sender, WaveInEventArgs e)
        {
            var frames = e.BytesRecorded / (4 * _channels);
            lock (_gate)
            {
                for (var frame = 0; frame < frames; frame++)
                {
                    float sum = 0;
                    for (var channel = 0; channel < _channels; channel++)
                    {
                        sum += BitConverter.ToSingle(e.Buffer, ((frame * _channels) + channel) * 4);
                    }

                    _mono.Add(sum / _channels);
                }
            }
        }
    }
}
