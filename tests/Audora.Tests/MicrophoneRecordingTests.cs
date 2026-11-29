using Audora.Core.Audio;
using Audora.Core.Cleanup;
using NAudio.Wave;

namespace Audora.Tests;

public class MicrophoneRecordingTests
{
    private sealed class PassDenoiser : IFrameDenoiser
    {
        public int FrameSize => 4;

        public float Process(float[] input, float[] output)
        {
            for (var i = 0; i < FrameSize; i++)
            {
                output[i] = input[i];
            }

            return 0f;
        }

        public void Dispose()
        {
        }
    }

    private static byte[] Bytes(params float[] samples)
    {
        var bytes = new byte[samples.Length * sizeof(float)];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static void AssertClose(float[] expected, float[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal((double)expected[i], (double)actual[i], 5);
        }
    }

    private static float[] ReadAll(ISampleProvider provider, int block)
    {
        var all = new List<float>();
        var buffer = new float[block];
        int read;
        while ((read = provider.Read(buffer, 0, block)) > 0)
        {
            all.AddRange(buffer.Take(read));
        }

        return all.ToArray();
    }

    [Fact]
    public void ANewRecordingIsEmpty()
    {
        var recording = new MicrophoneRecording(48000);

        Assert.True(recording.IsEmpty);
        Assert.Equal(TimeSpan.Zero, recording.Duration);
        Assert.Empty(recording.OriginalSamples());
        Assert.Empty(recording.CleanedSamples());
    }

    [Fact]
    public void TheDurationFollowsTheSound()
    {
        var recording = new MicrophoneRecording(48000);

        recording.AppendOriginal(new float[48000], 0, 48000);

        Assert.False(recording.IsEmpty);
        Assert.Equal(1.0, recording.Duration.TotalSeconds, 6);
    }

    [Fact]
    public void ARecordingStopsAtItsLimit()
    {
        var recording = new MicrophoneRecording(100, 1);

        recording.AppendOriginal(new float[250], 0, 250);
        recording.AppendOriginal(new float[50], 0, 50);

        Assert.Equal(100, recording.OriginalSamples().Length);
    }

    [Fact]
    public void BrokenSamplesAreCleanedBeforeTheyAreKept()
    {
        var recording = new MicrophoneRecording(48000);

        recording.AppendCleaned(new[] { 0.25f, float.NaN, float.PositiveInfinity, 1.5f, -2f }, 0, 5);

        AssertClose(new[] { 0.25f, 0f, 0f, 1f, -1f }, recording.CleanedSamples());
    }

    [Fact]
    public void TheCopiesYouGetAreIndependent()
    {
        var recording = new MicrophoneRecording(48000);
        recording.AppendOriginal(new[] { 0.1f, 0.2f }, 0, 2);

        var copy = recording.OriginalSamples();
        copy[0] = 0.9f;

        Assert.Equal(0.1f, recording.OriginalSamples()[0]);
    }

    [Fact]
    public void TheTwoSoundsAreKeptSeparately()
    {
        var recording = new MicrophoneRecording(10);

        recording.AppendOriginal(new[] { 0.1f, 0.2f, 0.3f }, 0, 3);
        recording.AppendCleaned(new[] { 0.5f, 0.6f }, 0, 2);

        AssertClose(new[] { 0.1f, 0.2f, 0.3f }, recording.OriginalSamples());
        AssertClose(new[] { 0.5f, 0.6f }, recording.CleanedSamples());
        Assert.Equal(0.3, recording.Duration.TotalSeconds, 6);
    }

    [Fact]
    public void TheCleaningFlagIsSetOnlyWhenMarked()
    {
        var recording = new MicrophoneRecording(48000);
        Assert.False(recording.CleaningWasOn);

        recording.MarkCleaningOn();

        Assert.True(recording.CleaningWasOn);
    }

    [Fact]
    public void TheDescriptionNamesTheMicrophoneAndTheLength()
    {
        var text = MicrophoneRecording.Describe("USB microphone", 12.04, true);

        Assert.Contains("Last test on USB microphone: 12 seconds.", text);
        Assert.Contains("kept in memory only", text);
        Assert.DoesNotContain("Noise removal was off", text);
    }

    [Fact]
    public void TheDescriptionUsesTheSingularAndRoundsToOneDecimal()
    {
        Assert.Contains("1 second.", MicrophoneRecording.Describe("m", 1.0, true));
        Assert.Contains("3.3 seconds.", MicrophoneRecording.Describe("m", 3.26, true));
    }

    [Fact]
    public void TheDescriptionSaysWhenNoiseRemovalWasOff()
    {
        var text = MicrophoneRecording.Describe(" ", 5, false);

        Assert.Contains("your microphone", text);
        Assert.Contains("Noise removal was off, so both versions sound the same.", text);
    }

    [Fact]
    public void ArrayPlaybackPlaysEverythingOnceThenStops()
    {
        var provider = new ArraySampleProvider(new[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f }, 48000);

        var all = ReadAll(provider, 2);

        AssertClose(new[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f }, all);
        Assert.Equal(0, provider.Read(new float[4], 0, 4));
    }

    [Fact]
    public void ArrayPlaybackIsMonoFloat()
    {
        var provider = new ArraySampleProvider(new float[3], 44100);

        Assert.Equal(1, provider.WaveFormat.Channels);
        Assert.Equal(44100, provider.WaveFormat.SampleRate);
        Assert.Equal(WaveFormatEncoding.IeeeFloat, provider.WaveFormat.Encoding);
    }

    [Fact]
    public void MonoSoundIsCopiedToEveryChannel()
    {
        var stereo = new MonoToChannelsSampleProvider(new ArraySampleProvider(new[] { 1f, 2f, 3f }, 48000), 2);
        AssertClose(new[] { 1f, 1f, 2f, 2f, 3f, 3f }, ReadAll(stereo, 4));
        Assert.Equal(2, stereo.WaveFormat.Channels);

        var six = new MonoToChannelsSampleProvider(new ArraySampleProvider(new[] { 1f, 2f }, 48000), 6);
        AssertClose(new[] { 1f, 1f, 1f, 1f, 1f, 1f, 2f, 2f, 2f, 2f, 2f, 2f }, ReadAll(six, 6));
    }

    [Fact]
    public void MonoSoundOnAMonoDeviceStaysAsItIs()
    {
        var mono = new MonoToChannelsSampleProvider(new ArraySampleProvider(new[] { 1f, 2f, 3f }, 48000), 1);

        AssertClose(new[] { 1f, 2f, 3f }, ReadAll(mono, 2));
    }

    [Fact]
    public void StereoSoundIsRefusedByTheMonoCopier()
    {
        var stereo = new MonoToChannelsSampleProvider(new ArraySampleProvider(new float[2], 48000), 2);

        Assert.Throws<ArgumentException>(() => new MonoToChannelsSampleProvider(stereo, 2));
    }

    [Fact]
    public void TheCleanerRecordsMonoSoundBeforeAndAfterCleaning()
    {
        using var cleaner = new MicrophoneCleaner(48000, 1, () => new PassDenoiser());
        var recording = new MicrophoneRecording(48000);
        cleaner.Recording = recording;
        var sound = new[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f };

        cleaner.Push(Bytes(sound), sound.Length * sizeof(float));
        cleaner.ReadAvailable();

        AssertClose(sound, recording.OriginalSamples());
        AssertClose(sound, recording.CleanedSamples());
    }

    [Fact]
    public void TheCleanerRecordsStereoSoundAsMono()
    {
        using var cleaner = new MicrophoneCleaner(48000, 2, () => new PassDenoiser());
        var recording = new MicrophoneRecording(48000);
        cleaner.Recording = recording;
        var sound = new[] { 0.2f, 0.4f, 0.6f, 0.8f };

        cleaner.Push(Bytes(sound), sound.Length * sizeof(float));
        cleaner.ReadAvailable();

        AssertClose(new[] { 0.3f, 0.7f }, recording.OriginalSamples());
    }

    [Fact]
    public void TheCleanerWorksWithoutARecording()
    {
        using var cleaner = new MicrophoneCleaner(48000, 1, () => new PassDenoiser());
        var sound = new[] { 0.1f, 0.2f, 0.3f };

        cleaner.Push(Bytes(sound), sound.Length * sizeof(float));

        Assert.Equal(3, cleaner.ReadAvailable());
        Assert.Null(cleaner.Recording);
    }

    [Fact]
    public void ASessionDoesNotRecordUnlessAsked()
    {
        using var session = new MicrophoneSession("some-id");

        Assert.False(session.RecordVoice);
        Assert.Null(session.Recording);
    }

    [Fact]
    public void RecordingCanBeSwitchedOnBeforeTheMicrophoneStarts()
    {
        using var session = new MicrophoneSession("some-id");

        session.RecordVoice = true;

        Assert.True(session.RecordVoice);
        Assert.Null(session.Recording);
    }
}
