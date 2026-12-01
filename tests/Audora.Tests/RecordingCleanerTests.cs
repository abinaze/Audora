using Audora.Core.Cleanup;
using NAudio.Wave;

namespace Audora.Tests;

public class RecordingCleanerTests
{
    // Frames of 480 and 1440 samples held back on top of the wrapper's frame, like DeepFilterNet.
    private sealed class DelayedDenoiser : IFrameDenoiser
    {
        private readonly Queue<float> _queue = new(new float[1440]);

        public int FrameSize => 480;

        public int AlgorithmicDelaySamples => 1440;

        public float Process(float[] input, float[] output)
        {
            for (var i = 0; i < FrameSize; i++)
            {
                _queue.Enqueue(input[i]);
                output[i] = _queue.Dequeue();
            }

            return 0f;
        }

        public void Dispose()
        {
        }
    }

    // Removes everything: the cleaned sound is silence.
    private sealed class MuteDenoiser : IFrameDenoiser
    {
        public int FrameSize => 480;

        public float Process(float[] input, float[] output)
        {
            Array.Clear(output, 0, FrameSize);
            return 0f;
        }

        public void Dispose()
        {
        }
    }

    private sealed class FixedSource : ISampleProvider
    {
        private readonly float[] _samples;
        private int _position;

        public FixedSource(float[] samples, int sampleRate, int channels)
        {
            _samples = samples;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, channels);
        }

        public WaveFormat WaveFormat { get; }

        public int Read(float[] buffer, int offset, int count)
        {
            var take = Math.Min(count, _samples.Length - _position);
            Array.Copy(_samples, _position, buffer, offset, take);
            _position += take;
            return take;
        }
    }

    private static float[] Signal(int frames, int channels)
    {
        var samples = new float[frames * channels];
        for (var i = 0; i < frames; i++)
        {
            for (var c = 0; c < channels; c++)
            {
                samples[(i * channels) + c] = (float)(0.4 * Math.Sin((i * 0.01) + c));
            }
        }

        return samples;
    }

    private static (float[] Samples, WaveFormat Format) Run(
        ISampleProvider source,
        Func<IFrameDenoiser> factory,
        float strength,
        IProgress<double>? progress = null,
        CancellationToken cancel = default)
    {
        var stream = new MemoryStream();
        RecordingCleaner.Clean(source, stream, factory, strength, () => 0.5, progress, cancel);
        using var reader = new WaveFileReader(new MemoryStream(stream.ToArray()));
        var provider = reader.ToSampleProvider();
        var all = new List<float>();
        var buffer = new float[4800];
        int read;
        while ((read = provider.Read(buffer, 0, buffer.Length)) > 0)
        {
            all.AddRange(buffer.Take(read));
        }

        return (all.ToArray(), reader.WaveFormat);
    }

    private static void AssertClose(float[] expected, float[] actual, double tolerance = 0.001)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.InRange(Math.Abs(expected[i] - actual[i]), 0.0, tolerance);
        }
    }

    [Fact]
    public void MonoSoundComesBackAsLongAsItWasAndInStep()
    {
        var input = Signal(10000, 1);

        var (output, format) = Run(new FixedSource(input, 48000, 1), () => new DelayedDenoiser(), 1f);

        Assert.Equal(1, format.Channels);
        Assert.Equal(48000, format.SampleRate);
        Assert.Equal(16, format.BitsPerSample);
        AssertClose(input, output);
    }

    [Fact]
    public void StereoChannelsStayApart()
    {
        var input = Signal(9000, 2);

        var (output, format) = Run(new FixedSource(input, 48000, 2), () => new DelayedDenoiser(), 1f);

        Assert.Equal(2, format.Channels);
        AssertClose(input, output);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1000)]
    [InlineData(1920)]
    [InlineData(1921)]
    public void SoundShorterThanTheDelayStillComesOutWhole(int frames)
    {
        var input = Signal(frames, 1);

        var (output, _) = Run(new FixedSource(input, 48000, 1), () => new DelayedDenoiser(), 1f);

        AssertClose(input, output);
    }

    [Fact]
    public void FullStrengthWithAMuteDenoiserGivesSilence()
    {
        var input = Signal(5000, 1);

        var (output, _) = Run(new FixedSource(input, 48000, 1), () => new MuteDenoiser(), 1f);

        Assert.Equal(input.Length, output.Length);
        Assert.All(output, sample => Assert.InRange(Math.Abs(sample), 0.0, 0.0005));
    }

    [Fact]
    public void HalfStrengthMixesTheOriginalAndTheCleanedSound()
    {
        var input = Signal(5000, 1);

        var (output, _) = Run(new FixedSource(input, 48000, 1), () => new MuteDenoiser(), 0.5f);

        var half = input.Select(sample => sample * 0.5f).ToArray();
        AssertClose(half, output);
    }

    [Fact]
    public void OtherSampleRatesAreConvertedTo48000()
    {
        var input = Signal(44100, 1);

        var (output, format) = Run(new FixedSource(input, 44100, 1), () => new DelayedDenoiser(), 1f);

        Assert.Equal(48000, format.SampleRate);
        Assert.InRange(output.Length, 47800, 48200);
    }

    [Fact]
    public void SoundWithMoreThanTwoChannelsIsRefused()
    {
        var source = new FixedSource(new float[600], 48000, 3);

        Assert.Throws<NotSupportedException>(() => RecordingCleaner.Clean(source, new MemoryStream(), () => new DelayedDenoiser(), 1f));
    }

    [Fact]
    public void ACancelledCleaningStops()
    {
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        var source = new FixedSource(Signal(20000, 1), 48000, 1);

        Assert.Throws<OperationCanceledException>(() =>
            RecordingCleaner.Clean(source, new MemoryStream(), () => new DelayedDenoiser(), 1f, null, null, cancel.Token));
    }

    private sealed class Reports : IProgress<double>
    {
        public List<double> Values { get; } = new();

        public void Report(double value) => Values.Add(value);
    }

    [Fact]
    public void ProgressEndsAtTheWholeFile()
    {
        var reports = new Reports();

        Run(new FixedSource(Signal(20000, 1), 48000, 1), () => new DelayedDenoiser(), 1f, reports);

        Assert.NotEmpty(reports.Values);
        Assert.All(reports.Values, value => Assert.InRange(value, 0.0, 1.0));
        Assert.Equal(1.0, reports.Values[^1]);
    }
}
