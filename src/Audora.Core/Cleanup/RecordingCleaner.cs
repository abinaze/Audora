using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Audora.Core.Cleanup;

/// <summary>What a cleaning run did.</summary>
public sealed record RecordingCleanResult(double Seconds, int Channels, bool CleaningFailed, string? Message);

/// <summary>
/// Removes noise from the sound of an audio file or the sound track of a video, offline, and writes a new 16-bit
/// 48 kHz WAV file. The cleaning adds a small delay, which is taken out again: the new sound is exactly as long as the
/// old one and lines up with the picture. Mono and stereo only. Nothing is sent anywhere.
/// </summary>
public static class RecordingCleaner
{
    /// <summary>Frames handled at a time.</summary>
    public const int ChunkFrames = 4800;

    /// <summary>
    /// Cleans the first audio track of <paramref name="inputPath"/> into a new file. It never replaces a file that
    /// exists, and it removes a half-written file when it is stopped or fails.
    /// </summary>
    public static RecordingCleanResult CleanFile(
        string inputPath,
        string outputPath,
        Func<IFrameDenoiser> denoiserFactory,
        float strength,
        IProgress<double>? progress = null,
        CancellationToken cancel = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        if (File.Exists(outputPath))
        {
            throw new IOException("The output file already exists, so it was not replaced.");
        }

        using var reader = new MediaFoundationReader(inputPath);
        var length = Math.Max(1L, reader.Length);
        var created = false;
        try
        {
            using var stream = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write);
            created = true;
            return Clean(
                reader.ToSampleProvider(),
                stream,
                denoiserFactory,
                strength,
                () => Math.Clamp((double)reader.Position / length, 0.0, 1.0),
                progress,
                cancel);
        }
        catch
        {
            if (created)
            {
                try
                {
                    File.Delete(outputPath);
                }
                catch (Exception caught)
                {
                    AudoraDiagnostics.Report("RecordingCleaner.cs:62", caught);
                    // leave it if it cannot be removed
                }
            }

            throw;
        }
    }

    /// <summary>Cleans <paramref name="source"/> and writes a WAV file to <paramref name="output"/>.</summary>
    public static RecordingCleanResult Clean(
        ISampleProvider source,
        Stream output,
        Func<IFrameDenoiser> denoiserFactory,
        float strength,
        Func<double>? fraction = null,
        IProgress<double>? progress = null,
        CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(denoiserFactory);

        var channels = source.WaveFormat.Channels;
        if (channels is < 1 or > 2)
        {
            throw new NotSupportedException("Only mono and stereo sound can be cleaned.");
        }

        if (source.WaveFormat.SampleRate != VoiceCleaner.SampleRate)
        {
            source = new WdlResamplingSampleProvider(source, VoiceCleaner.SampleRate);
        }

        // The cleaning holds the sound back by a fixed number of frames. The same number is dropped from the start,
        // and the end is flushed with silence, so the new sound is as long as the old one and in step with it.
        int latency;
        using (var probe = denoiserFactory())
        {
            latency = probe.FrameSize + probe.AlgorithmicDelaySamples;
        }

        using var cleaner = new VoiceCleaner(channels, denoiserFactory, 1);
        cleaner.Strength = Math.Clamp(strength, 0f, 1f);
        cleaner.Enabled = true;
        long skip = cleaner.Failed ? 0 : latency;

        using var writer = new WaveFileWriter(output, new WaveFormat(VoiceCleaner.SampleRate, 16, channels));
        var buffer = new float[ChunkFrames * channels];
        long fed = 0;
        long written = 0;

        void Emit(int frames)
        {
            var drop = (int)Math.Min(skip, frames);
            skip -= drop;
            var count = frames - drop;
            if (count > 0)
            {
                writer.WriteSamples(buffer, drop * channels, count * channels);
                written += count;
            }
        }

        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancel.ThrowIfCancellationRequested();
            var frames = read / channels;
            if (frames == 0)
            {
                continue;
            }

            cleaner.Process(buffer, 0, frames * channels);
            fed += frames;
            Emit(frames);
            if (fraction is not null)
            {
                progress?.Report(fraction());
            }
        }

        while (fed - written > 0)
        {
            cancel.ThrowIfCancellationRequested();
            var frames = (int)Math.Min(fed - written, ChunkFrames);
            Array.Clear(buffer, 0, frames * channels);
            cleaner.Process(buffer, 0, frames * channels);
            Emit(frames);
        }

        progress?.Report(1.0);
        return new RecordingCleanResult((double)written / VoiceCleaner.SampleRate, channels, cleaner.Failed, cleaner.Error);
    }
}
