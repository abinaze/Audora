using NAudio.Wave;

namespace Audora.Core.Audio;

/// <summary>Plays one mono sound on every channel of a device, for example both sides of a stereo pair.</summary>
public sealed class MonoToChannelsSampleProvider : ISampleProvider
{
    private readonly ISampleProvider _mono;
    private readonly int _channels;
    private float[] _scratch = Array.Empty<float>();

    public MonoToChannelsSampleProvider(ISampleProvider mono, int channels)
    {
        ArgumentNullException.ThrowIfNull(mono);
        if (mono.WaveFormat.Channels != 1)
        {
            throw new ArgumentException("The sound must be mono.", nameof(mono));
        }

        if (channels < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(channels), "There must be at least one channel.");
        }

        _mono = mono;
        _channels = channels;
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(mono.WaveFormat.SampleRate, channels);
    }

    public WaveFormat WaveFormat { get; }

    public int Read(float[] buffer, int offset, int count)
    {
        var frames = count / _channels;
        if (frames <= 0)
        {
            return 0;
        }

        if (_scratch.Length < frames)
        {
            _scratch = new float[frames];
        }

        var read = _mono.Read(_scratch, 0, frames);
        for (var i = 0; i < read; i++)
        {
            for (var channel = 0; channel < _channels; channel++)
            {
                buffer[offset + (i * _channels) + channel] = _scratch[i];
            }
        }

        return read * _channels;
    }
}
