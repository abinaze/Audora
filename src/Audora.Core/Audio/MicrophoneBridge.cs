using Audora.Core.Cleanup;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Audora.Core.Audio;

/// <summary>
/// Listens to a real microphone, cleans its voice, and plays the cleaned voice into a virtual cable. Other apps then
/// record from the cable's microphone side. Nothing is saved, and nothing leaves the computer. It never changes a
/// Windows default device. If anything fails it stops by itself and says why through <see cref="Stopped"/>.
/// </summary>
public sealed class MicrophoneBridge : IDisposable
{
    private const int PrefillMilliseconds = 40;
    private const int BufferMilliseconds = 400;
    private const int OutputLatencyMilliseconds = 60;

    private readonly object _gate = new();
    private readonly string _microphoneId;
    private readonly string _cableRenderId;
    private readonly string _appFolder;
    private readonly Action<float[], int> _sink;
    private string _engine = NoiseEngines.Default;
    private float _strength = 1f;
    private MMDeviceEnumerator? _enumerator;
    private MMDevice? _microphone;
    private MMDevice? _cable;
    private WasapiCapture? _capture;
    private WasapiOut? _output;
    private MicrophoneCleaner? _cleaner;
    private BufferedWaveProvider? _buffer;
    private NoiseEngineSelector? _selector;
    private byte[] _bytes = new byte[4096];
    private bool _running;
    private bool _disposed;
    private int _stopRaised;

    /// <param name="microphoneId">The Windows id of the real microphone.</param>
    /// <param name="cableRenderId">The Windows id of the cable's playback side (for example "CABLE Input").</param>
    public MicrophoneBridge(string microphoneId, string cableRenderId, string? appFolder = null)
    {
        _microphoneId = microphoneId ?? throw new ArgumentNullException(nameof(microphoneId));
        _cableRenderId = cableRenderId ?? throw new ArgumentNullException(nameof(cableRenderId));
        _appFolder = string.IsNullOrWhiteSpace(appFolder) ? AppContext.BaseDirectory : appFolder;
        _sink = WriteCleaned;
    }

    /// <summary>Raised on a background thread when the bridge ends by itself, with a plain sentence saying why.</summary>
    public event Action<string>? Stopped;

    /// <summary>"Standard" or "Studio". Read when the bridge starts.</summary>
    public string Engine
    {
        get
        {
            lock (_gate)
            {
                return _engine;
            }
        }

        set
        {
            lock (_gate)
            {
                _engine = NoiseEngines.Normalize(value);
            }
        }
    }

    /// <summary>How much of the cleaned voice is used, from 0 to 1. A change takes effect at once.</summary>
    public float Strength
    {
        get
        {
            lock (_gate)
            {
                return _strength;
            }
        }

        set
        {
            lock (_gate)
            {
                _strength = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 1f;
                if (_cleaner is not null)
                {
                    _cleaner.Strength = _strength;
                }
            }
        }
    }

    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _running;
            }
        }
    }

    /// <summary>The engine in use, or the one that will be tried first.</summary>
    public string ActiveEngine
    {
        get
        {
            lock (_gate)
            {
                return _selector?.ActiveEngine ?? _engine;
            }
        }
    }

    /// <summary>A plain sentence when Studio was wanted but Standard is used. Null otherwise.</summary>
    public string? EngineNote
    {
        get
        {
            lock (_gate)
            {
                return _selector?.FallbackReason;
            }
        }
    }

    /// <summary>Starts the bridge. Returns null when it is running, or a plain sentence saying why not.</summary>
    public string? Start()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return "The bridge is closed.";
            }

            if (_running)
            {
                return null;
            }

            if (string.Equals(_microphoneId, _cableRenderId, StringComparison.OrdinalIgnoreCase))
            {
                return "Choose your real microphone, not the cable.";
            }

            try
            {
                _stopRaised = 0;
                _enumerator = new MMDeviceEnumerator();
                _microphone = _enumerator.GetDevice(_microphoneId);
                _cable = _enumerator.GetDevice(_cableRenderId);

                var capture = new WasapiCapture(_microphone);
                _capture = capture;
                var format = capture.WaveFormat;
                if (format.BitsPerSample != 32 || format.Channels is < 1 or > 2)
                {
                    Teardown();
                    return $"This microphone's sound format ({format.BitsPerSample}-bit, {format.Channels} channels) is not supported.";
                }

                var selector = NoiseEngineSelector.ForMicrophone(_engine, _appFolder);
                _selector = selector;
                var cleaner = new MicrophoneCleaner(format.SampleRate, format.Channels, selector.Create);
                _cleaner = cleaner;
                if (!cleaner.IsSupported)
                {
                    Teardown();
                    return cleaner.UnavailableReason ?? "Noise removal is not available for this microphone.";
                }

                cleaner.Strength = _strength;
                cleaner.Enabled = true;

                var mix = _cable.AudioClient.MixFormat;
                var buffer = new BufferedWaveProvider(WaveFormat.CreateIeeeFloatWaveFormat(format.SampleRate, 1))
                {
                    BufferDuration = TimeSpan.FromMilliseconds(BufferMilliseconds),
                    DiscardOnBufferOverflow = true,
                    ReadFully = true,
                };
                _buffer = buffer;

                // A little silence first, so the cable does not run dry between pieces of sound.
                var prefill = new byte[format.SampleRate * PrefillMilliseconds / 1000 * sizeof(float)];
                buffer.AddSamples(prefill, 0, prefill.Length);

                ISampleProvider provider = buffer.ToSampleProvider();
                if (format.SampleRate != mix.SampleRate)
                {
                    provider = new WdlResamplingSampleProvider(provider, mix.SampleRate);
                }

                provider = new MonoToChannelsSampleProvider(provider, mix.Channels);

                var output = new WasapiOut(_cable, AudioClientShareMode.Shared, true, OutputLatencyMilliseconds);
                _output = output;
                output.PlaybackStopped += OnOutputStopped;
                output.Init(provider.ToWaveProvider());

                capture.DataAvailable += OnData;
                capture.RecordingStopped += OnCaptureStopped;
                output.Play();
                capture.StartRecording();
                _running = true;
                return null;
            }
            catch (Exception ex)
            {
                Teardown();
                return Describe(ex);
            }
        }
    }

    /// <summary>Stops the bridge. Safe to call at any time.</summary>
    public void Stop()
    {
        lock (_gate)
        {
            Teardown();
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            Teardown();
        }
    }

    private static string Describe(Exception ex)
    {
        var text = string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message.Trim();
        return "Windows could not start the bridge: " + text;
    }

    private void OnData(object? sender, WaveInEventArgs e)
    {
        try
        {
            var cleaner = _cleaner;
            if (cleaner is null)
            {
                return;
            }

            cleaner.Push(e.Buffer, e.BytesRecorded);
            cleaner.ReadAvailable(_sink);
        }
        catch (Exception ex)
        {
            Fail("The bridge stopped: " + (string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message.Trim()));
        }
    }

    private void WriteCleaned(float[] samples, int count)
    {
        var buffer = _buffer;
        if (buffer is null || count <= 0)
        {
            return;
        }

        var bytes = count * sizeof(float);
        if (_bytes.Length < bytes)
        {
            _bytes = new byte[bytes];
        }

        Buffer.BlockCopy(samples, 0, _bytes, 0, bytes);
        buffer.AddSamples(_bytes, 0, bytes);
    }

    private void OnCaptureStopped(object? sender, StoppedEventArgs e)
    {
        Fail(e.Exception is null
            ? "The microphone stopped, so the bridge stopped too."
            : "The microphone stopped working: " + e.Exception.Message.Trim());
    }

    private void OnOutputStopped(object? sender, StoppedEventArgs e)
    {
        Fail(e.Exception is null
            ? "The cable stopped playing, so the bridge stopped too."
            : "The cable stopped working: " + e.Exception.Message.Trim());
    }

    // Called from an audio thread. It stops the bridge on another thread, so no audio thread waits for itself.
    private void Fail(string reason)
    {
        if (Interlocked.Exchange(ref _stopRaised, 1) != 0)
        {
            return;
        }

        ThreadPool.QueueUserWorkItem(_ =>
        {
            Stop();
            Stopped?.Invoke(reason);
        });
    }

    // Called with the lock held. The handlers are removed first, so no audio thread comes back in while stopping.
    private void Teardown()
    {
        var capture = _capture;
        var output = _output;
        var cleaner = _cleaner;
        var microphone = _microphone;
        var cable = _cable;
        var enumerator = _enumerator;
        _capture = null;
        _output = null;
        _cleaner = null;
        _buffer = null;
        _selector = null;
        _microphone = null;
        _cable = null;
        _enumerator = null;
        _running = false;

        if (capture is not null)
        {
            capture.DataAvailable -= OnData;
            capture.RecordingStopped -= OnCaptureStopped;
            try { capture.StopRecording(); } catch { }
            try { capture.Dispose(); } catch { }
        }

        if (output is not null)
        {
            output.PlaybackStopped -= OnOutputStopped;
            try { output.Stop(); } catch { }
            try { output.Dispose(); } catch { }
        }

        try { cleaner?.Dispose(); } catch { }
        try { microphone?.Dispose(); } catch { }
        try { cable?.Dispose(); } catch { }
        try { enumerator?.Dispose(); } catch { }
    }
}
