using NAudio.Wave;

namespace Audora.Core.Audio;

/// <summary>Plays mono samples from an array once, then ends.</summary>
public sealed class ArraySampleProvider : ISampleProvider
{
    private readonly float[] _samples;
    private int _position;

    public ArraySampleProvider(float[] samples, int sampleRate)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (sampleRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate), "The sample rate must be above zero.");
        }

        _samples = samples;
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);
    }

    public WaveFormat WaveFormat { get; }

    public int Read(float[] buffer, int offset, int count)
    {
        var take = Math.Min(count, _samples.Length - _position);
        if (take <= 0)
        {
            return 0;
        }

        Array.Copy(_samples, _position, buffer, offset, take);
        _position += take;
        return take;
    }
}
