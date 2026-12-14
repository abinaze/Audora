using Audora.Core.Cleanup;

namespace Audora.Core.Diagnostics;

/// <summary>How much louder or quieter one pitch range of the copy is than the original, apart from the overall level.</summary>
public sealed record FidelityBand(string Label, double DifferenceDb);

/// <summary>What a comparison of the original sound with the copy that Audora sent to a device found.</summary>
public sealed record FidelityReport(
    bool Enough,
    string NotEnoughReason,
    int SampleRate,
    double SecondsCompared,
    double LevelDifferenceDb,
    double SimilarityDb,
    int Gaps,
    double GapMilliseconds,
    double DriftMilliseconds,
    double DriftSeconds,
    IReadOnlyList<FidelityBand> Bands);

/// <summary>
/// Compares the sound Windows plays on the default output (the original) with the sound Audora sends to another device
/// (the copy). Both are mono and have the same sample rate. The copy may start recording up to a second and a half
/// before the original, or up to four seconds after it. Nothing here touches audio devices.
/// </summary>
public static class FidelityAnalysis
{
    private const int Decimation = 8;
    private const double MaxLagSeconds = 4.0;
    private const double PadSeconds = 1.5;
    private const int FftSize = 4096;
    private const double GapWindowSeconds = 0.005;
    private const int DriftSearch = 64;
    private static readonly double[] BandCenters = { 31.25, 62.5, 125, 250, 500, 1000, 2000, 4000, 8000, 16000 };
    private static readonly string[] BandLabels = { "31 Hz", "62 Hz", "125 Hz", "250 Hz", "500 Hz", "1 kHz", "2 kHz", "4 kHz", "8 kHz", "16 kHz" };

    public static FidelityReport Compare(float[] reference, float[] estimate, int sampleRate)
    {
        var minimum = sampleRate * 5;
        if (reference.Length < minimum || estimate.Length < minimum)
        {
            return NotEnough("The recording was too short.", sampleRate);
        }

        var referenceRms = SignalMetrics.Rms(reference);
        if (referenceRms < 0.002)
        {
            return NotEnough("No sound was playing on the default output.", sampleRate);
        }

        // Silence is put in front of the copy, so a copy that began recording a little before the original still lines up.
        var padded = new float[(int)(PadSeconds * sampleRate) + estimate.Length];
        Array.Copy(estimate, 0, padded, padded.Length - estimate.Length, estimate.Length);
        estimate = padded;

        var delay = FindDelay(reference, estimate, sampleRate);
        if (delay < 0)
        {
            return NotEnough("The copy could not be lined up with the original.", sampleRate);
        }

        var trim = (int)(0.4 * sampleRate);
        var start = trim;
        var length = Math.Min(reference.Length, estimate.Length - delay) - 2 * trim;
        if (length < sampleRate * 3)
        {
            return NotEnough("The recording was too short after lining it up.", sampleRate);
        }

        var referencePart = new ReadOnlySpan<float>(reference, start, length);
        var estimatePart = new ReadOnlySpan<float>(estimate, start + delay, length);

        var level = SignalMetrics.Db(SignalMetrics.Rms(estimatePart) / Math.Max(SignalMetrics.Rms(referencePart), 1e-9));
        var similarity = SignalMetrics.SiSdr(referencePart, estimatePart);
        var (gaps, gapMs) = CountGaps(referencePart, estimatePart, sampleRate);
        var (drift, driftSeconds) = MeasureDrift(reference, estimate, delay, start, length, sampleRate);
        var bands = BandDifferences(referencePart, estimatePart, sampleRate, level);

        return new FidelityReport(true, string.Empty, sampleRate, length / (double)sampleRate, level, similarity, gaps, gapMs, drift, driftSeconds, bands);
    }

    private static FidelityReport NotEnough(string reason, int sampleRate) =>
        new(false, reason, sampleRate, 0, 0, 0, 0, 0, 0, 0, Array.Empty<FidelityBand>());

    /// <summary>How many samples the copy lags the original, found coarsely on a thinned-out sound, then exactly. -1 if none.</summary>
    internal static int FindDelay(float[] reference, float[] estimate, int sampleRate)
    {
        var coarseReference = Thin(reference);
        var coarseEstimate = Thin(estimate);
        var maxCoarse = (int)(MaxLagSeconds * sampleRate / Decimation);
        var window = Math.Min(3 * sampleRate / Decimation, Math.Min(coarseReference.Length, coarseEstimate.Length) - maxCoarse);
        if (window < 2000)
        {
            return -1;
        }

        var begin = (Math.Min(coarseReference.Length, coarseEstimate.Length) - maxCoarse - window) / 2;
        var bestCoarse = -1;
        var bestScore = 0.0;
        for (var lag = 0; lag <= maxCoarse; lag++)
        {
            double score = 0;
            for (var i = 0; i < window; i++)
            {
                score += (double)coarseReference[begin + i] * coarseEstimate[begin + i + lag];
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestCoarse = lag;
            }
        }

        if (bestCoarse < 0)
        {
            return -1;
        }

        var center = bestCoarse * Decimation;
        return Refine(reference, estimate, center, Decimation + 2, (int)(1.5 * sampleRate), sampleRate);
    }

    /// <summary>The lag near <paramref name="center"/> where a piece from the middle of the original matches the copy best.</summary>
    private static int Refine(float[] reference, float[] estimate, int center, int range, int window, int sampleRate)
    {
        var usable = Math.Min(reference.Length, estimate.Length - center - range);
        var length = Math.Min(window, usable - range);
        if (length < 1000)
        {
            return center;
        }

        var begin = Math.Max(range, (usable - length) / 2);
        return BestLagAt(reference, estimate, begin, length, center, range);
    }

    private static int BestLagAt(float[] reference, float[] estimate, int begin, int length, int center, int range)
    {
        var best = Math.Max(0, center);
        var bestScore = double.NegativeInfinity;
        for (var lag = Math.Max(0, center - range); lag <= center + range; lag++)
        {
            if (begin + length + lag > estimate.Length || begin + length > reference.Length)
            {
                break;
            }

            double score = 0;
            for (var i = 0; i < length; i++)
            {
                score += (double)reference[begin + i] * estimate[begin + i + lag];
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = lag;
            }
        }

        return best;
    }

    private static float[] Thin(float[] samples)
    {
        var result = new float[samples.Length / Decimation];
        for (var i = 0; i < result.Length; i++)
        {
            float sum = 0;
            for (var k = 0; k < Decimation; k++)
            {
                sum += samples[i * Decimation + k];
            }

            result[i] = sum / Decimation;
        }

        return result;
    }

    /// <summary>Counts the short moments where the original plays but the copy is almost silent.</summary>
    internal static (int Gaps, double Milliseconds) CountGaps(ReadOnlySpan<float> reference, ReadOnlySpan<float> estimate, int sampleRate)
    {
        var window = Math.Max(1, (int)(GapWindowSeconds * sampleRate));
        var referenceLevel = SignalMetrics.Rms(reference);
        var gaps = 0;
        var gapWindows = 0;
        var inGap = false;
        for (var at = 0; at + window <= reference.Length; at += window)
        {
            var original = SignalMetrics.Rms(reference.Slice(at, window));
            var copy = SignalMetrics.Rms(estimate.Slice(at, window));
            var missing = original > referenceLevel * 0.2 && copy < original * 0.05;
            if (missing)
            {
                gapWindows++;
                if (!inGap)
                {
                    gaps++;
                }
            }

            inGap = missing;
        }

        return (gaps, gapWindows * GapWindowSeconds * 1000.0);
    }

    /// <summary>How much the lag changed between the start and the end of the recording, in milliseconds.</summary>
    internal static (double Milliseconds, double Seconds) MeasureDrift(float[] reference, float[] estimate, int delay, int start, int length, int sampleRate)
    {
        var piece = Math.Min(2 * sampleRate, length / 3);
        if (piece < sampleRate)
        {
            return (0, 0);
        }

        var first = BestLagAt(reference, estimate, start, piece, delay, DriftSearch);
        var secondStart = start + length - piece;
        var second = BestLagAt(reference, estimate, secondStart, piece, delay, DriftSearch);
        var seconds = (secondStart - start) / (double)sampleRate;
        return ((second - first) * 1000.0 / sampleRate, seconds);
    }

    /// <summary>Compares the loudness of ten pitch ranges, after removing the overall level difference.</summary>
    internal static IReadOnlyList<FidelityBand> BandDifferences(ReadOnlySpan<float> reference, ReadOnlySpan<float> estimate, int sampleRate, double overallDb)
    {
        var referencePower = new double[FftSize / 2];
        var estimatePower = new double[FftSize / 2];
        var window = new double[FftSize];
        for (var i = 0; i < FftSize; i++)
        {
            window[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (FftSize - 1));
        }

        var re = new double[FftSize];
        var im = new double[FftSize];
        for (var at = 0; at + FftSize <= reference.Length; at += FftSize / 2)
        {
            Accumulate(reference.Slice(at, FftSize), window, re, im, referencePower);
            Accumulate(estimate.Slice(at, FftSize), window, re, im, estimatePower);
        }

        var result = new List<FidelityBand>();
        var nyquist = sampleRate / 2.0;
        for (var b = 0; b < BandCenters.Length; b++)
        {
            var low = BandCenters[b] / Math.Sqrt(2);
            var high = Math.Min(BandCenters[b] * Math.Sqrt(2), nyquist);
            if (low >= nyquist)
            {
                continue;
            }

            double referenceSum = 0;
            double estimateSum = 0;
            for (var bin = 1; bin < FftSize / 2; bin++)
            {
                var frequency = bin * sampleRate / (double)FftSize;
                if (frequency >= low && frequency < high)
                {
                    referenceSum += referencePower[bin];
                    estimateSum += estimatePower[bin];
                }
            }

            if (referenceSum <= 1e-12)
            {
                continue;
            }

            var difference = 10.0 * Math.Log10(Math.Max(estimateSum, 1e-15) / referenceSum) - overallDb;
            result.Add(new FidelityBand(BandLabels[b], difference));
        }

        return result;
    }

    private static void Accumulate(ReadOnlySpan<float> frame, double[] window, double[] re, double[] im, double[] power)
    {
        for (var i = 0; i < FftSize; i++)
        {
            re[i] = frame[i] * window[i];
            im[i] = 0;
        }

        Fft(re, im);
        for (var bin = 0; bin < FftSize / 2; bin++)
        {
            power[bin] += re[bin] * re[bin] + im[bin] * im[bin];
        }
    }

    /// <summary>A plain radix-2 FFT in place. The length must be a power of two.</summary>
    internal static void Fft(double[] re, double[] im)
    {
        var n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            var bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1)
            {
                j ^= bit;
            }

            j ^= bit;
            if (i < j)
            {
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
        }

        for (var length = 2; length <= n; length <<= 1)
        {
            var angle = -2 * Math.PI / length;
            var wr = Math.Cos(angle);
            var wi = Math.Sin(angle);
            for (var i = 0; i < n; i += length)
            {
                double cr = 1;
                double ci = 0;
                for (var k = 0; k < length / 2; k++)
                {
                    var ur = re[i + k];
                    var ui = im[i + k];
                    var vr = re[i + k + length / 2] * cr - im[i + k + length / 2] * ci;
                    var vi = re[i + k + length / 2] * ci + im[i + k + length / 2] * cr;
                    re[i + k] = ur + vr;
                    im[i + k] = ui + vi;
                    re[i + k + length / 2] = ur - vr;
                    im[i + k + length / 2] = ui - vi;
                    var nr = cr * wr - ci * wi;
                    ci = cr * wi + ci * wr;
                    cr = nr;
                }
            }
        }
    }
}
