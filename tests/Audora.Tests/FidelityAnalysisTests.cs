using Audora.Core.Diagnostics;

namespace Audora.Tests;

/// <summary>The Quality check compares what Windows plays with the copy Audora sends. These tests use made-up sound.</summary>
public class FidelityAnalysisTests
{
    private const int Rate = 48000;

    private static float[] PinkNoise(int seconds)
    {
        var random = new Random(7);
        var x = new float[Rate * seconds];
        float b0 = 0, b1 = 0, b2 = 0;
        for (var i = 0; i < x.Length; i++)
        {
            var white = (float)((random.NextDouble() * 2) - 1);
            b0 = (0.99765f * b0) + (white * 0.0990460f);
            b1 = (0.96300f * b1) + (white * 0.2965164f);
            b2 = (0.57000f * b2) + (white * 1.0526913f);
            x[i] = (b0 + b1 + b2 + (white * 0.1848f)) * 0.05f;
        }

        return x;
    }

    /// <summary>A copy that is late by <paramref name="lag"/> samples, scaled by <paramref name="gain"/>.</summary>
    private static float[] Copy(float[] original, int lag, float gain = 1f)
    {
        var copy = new float[original.Length + lag];
        for (var i = 0; i < copy.Length; i++)
        {
            var from = i - lag;
            if (from >= 0 && from < original.Length)
            {
                copy[i] = original[from] * gain;
            }
        }

        return copy;
    }

    [Fact]
    public void AnExactLateCopyIsClean()
    {
        var original = PinkNoise(14);
        var report = FidelityAnalysis.Compare(original, Copy(original, (int)(1.2345 * Rate)), Rate);

        Assert.True(report.Enough);
        Assert.InRange(report.LevelDifferenceDb, -0.1, 0.1);
        Assert.True(report.SimilarityDb > 50);
        Assert.Equal(0, report.Gaps);
        Assert.InRange(report.DriftMilliseconds, -0.1, 0.1);
        Assert.Contains("passes the sound on cleanly", FidelityText.Describe(report).Last());
    }

    [Fact]
    public void ACopyThatStartsBeforeTheOriginalStillLinesUp()
    {
        var original = PinkNoise(14);
        var report = FidelityAnalysis.Compare(original, Copy(original, -(int)(0.3 * Rate)), Rate);

        Assert.True(report.Enough);
        Assert.True(report.SimilarityDb > 50);
    }

    [Fact]
    public void AQuieterCopyIsReportedInDecibels()
    {
        var original = PinkNoise(14);
        var report = FidelityAnalysis.Compare(original, Copy(original, Rate, 0.7079f), Rate);

        Assert.InRange(report.LevelDifferenceDb, -3.2, -2.8);
        Assert.Contains("quieter", FidelityText.Describe(report)[0]);
        Assert.Contains("changes the sound", FidelityText.Describe(report).Last());
    }

    [Fact]
    public void ShortStopsAreCounted()
    {
        var original = PinkNoise(14);
        var copy = Copy(original, Rate);
        foreach (var second in new[] { 3, 6, 9 })
        {
            for (var i = 0; i < Rate / 100; i++)
            {
                copy[Rate + (second * Rate) + i] = 0;
            }
        }

        var report = FidelityAnalysis.Compare(original, copy, Rate);

        Assert.Equal(3, report.Gaps);
        Assert.Contains("crackles or skips", string.Join(' ', FidelityText.Describe(report)));
    }

    [Fact]
    public void AMuffledCopyShowsInTheHighPitchRanges()
    {
        var original = PinkNoise(14);
        var copy = Copy(original, Rate);
        float y = 0;
        for (var i = 0; i < copy.Length; i++)
        {
            y += 0.35f * (copy[i] - y);
            copy[i] = y;
        }

        var report = FidelityAnalysis.Compare(original, copy, Rate);
        var top = report.Bands.Last(b => b.Label == "16 kHz");

        Assert.True(top.DifferenceDb < -5);
        Assert.Contains("16 kHz", FidelityText.Describe(report)[1]);
    }

    [Fact]
    public void ASlowClockShowsAsDrift()
    {
        var original = PinkNoise(14);
        var copy = new float[original.Length + Rate];
        for (var i = 0; i < copy.Length; i++)
        {
            var source = (i - Rate) * 1.0003;
            if (source < 0 || source >= original.Length - 1)
            {
                continue;
            }

            var whole = (int)source;
            var part = (float)(source - whole);
            copy[i] = (original[whole] * (1 - part)) + (original[whole + 1] * part);
        }

        var report = FidelityAnalysis.Compare(original, copy, Rate);

        Assert.True(Math.Abs(report.DriftMilliseconds) > 1);
        Assert.Contains("clocks differ", string.Join(' ', FidelityText.Describe(report)));
    }

    [Fact]
    public void SilenceOnTheDefaultOutputMeasuresNothing()
    {
        var original = PinkNoise(14);
        var report = FidelityAnalysis.Compare(new float[Rate * 14], Copy(original, Rate), Rate);

        Assert.False(report.Enough);
        Assert.Contains("Nothing was measured", FidelityText.Describe(report)[0]);
    }

    [Fact]
    public void ATooShortRecordingMeasuresNothing()
    {
        var original = PinkNoise(3);
        var report = FidelityAnalysis.Compare(original, Copy(original, 1000), Rate);

        Assert.False(report.Enough);
    }
}
