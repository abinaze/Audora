using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Audora.Core.Audio;

/// <summary>
/// Plays a recording on the Windows default output in shared mode. It never changes the Windows volume and never
/// uses exclusive mode. Stop ends the sound at once. <see cref="Finished"/> is raised when the sound ends by itself.
/// </summary>
public sealed class RecordingPlayer : IDisposable
{
    private readonly object _gate = new();
    private MMDeviceEnumerator? _enumerator;
    private WasapiOut? _out;
    private MMDevice? _device;
    private bool _disposed;

    /// <summary>Raised on a background thread when the sound has played to the end, or the device stopped.</summary>
    public event Action? Finished;

    public bool IsPlaying
    {
        get
        {
            lock (_gate)
            {
                return _out is not null;
            }
        }
    }

    /// <summary>Plays mono samples. Returns null when it started, or a plain sentence saying why not.</summary>
    public string? Play(float[] samples, int sampleRate)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (samples.Length == 0 || sampleRate <= 0)
        {
            return "There is nothing to play.";
        }

        Stop();

        MMDevice? device = null;
        WasapiOut? output = null;
        try
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return "The player is closed.";
                }

                _enumerator ??= new MMDeviceEnumerator();
                device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            }

            var mix = device.AudioClient.MixFormat;
            ISampleProvider provider = new ArraySampleProvider(samples, sampleRate);
            if (mix.SampleRate != sampleRate)
            {
                provider = new WdlResamplingSampleProvider(provider, mix.SampleRate);
            }

            provider = new MonoToChannelsSampleProvider(provider, mix.Channels);

            output = new WasapiOut(device, AudioClientShareMode.Shared, true, 100);
            output.PlaybackStopped += OnStopped;
            output.Init(provider.ToWaveProvider());
            output.Play();

            lock (_gate)
            {
                _device = device;
                _out = output;
            }

            return null;
        }
        catch (Exception ex)
        {
            if (output is not null)
            {
                output.PlaybackStopped -= OnStopped;
                try
                {
                    output.Dispose();
                }
                catch (Exception caught)
                {
                    AudoraDiagnostics.Report("RecordingPlayer.cs:90", caught);
                    // already gone
                }
            }

            try
            {
                device?.Dispose();
            }
            catch (Exception caught)
            {
                AudoraDiagnostics.Report("RecordingPlayer.cs:100", caught);
                // already gone
            }

            return "Windows could not play the recording: " + (string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message);
        }
    }

    /// <summary>Ends the sound at once and lets go of the device. Safe to call at any time.</summary>
    public void Stop()
    {
        WasapiOut? output;
        MMDevice? device;
        lock (_gate)
        {
            output = _out;
            device = _device;
            _out = null;
            _device = null;
        }

        if (output is not null)
        {
            output.PlaybackStopped -= OnStopped;
            try
            {
                output.Stop();
            }
            catch (Exception caught)
            {
                AudoraDiagnostics.Report("RecordingPlayer.cs:129", caught);
                // already stopped or the device is gone
            }

            try
            {
                output.Dispose();
            }
            catch (Exception caught)
            {
                AudoraDiagnostics.Report("RecordingPlayer.cs:138", caught);
                // already gone
            }
        }

        device?.Dispose();
    }

    public void Dispose()
    {
        Stop();
        lock (_gate)
        {
            _disposed = true;
            _enumerator?.Dispose();
            _enumerator = null;
        }
    }

    private void OnStopped(object? sender, StoppedEventArgs e) => Finished?.Invoke();
}
