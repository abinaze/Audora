namespace Audora.Core.Diagnostics;

/// <summary>Turns a <see cref="FidelityReport"/> into short plain sentences and one verdict.</summary>
public static class FidelityText
{
    /// <summary>Loudness within this many decibels counts as the same.</summary>
    public const double SameLevelDb = 0.5;

    /// <summary>A similarity score at or above this many decibels counts as a clean copy.</summary>
    public const double CleanScoreDb = 40;

    /// <summary>A pitch range within this many decibels of the original counts as the same.</summary>
    public const double SameBandDb = 1.5;

    /// <summary>A timing change below this many milliseconds over the recording counts as steady.</summary>
    public const double SteadyDriftMs = 0.5;

    public static IReadOnlyList<string> Describe(FidelityReport report)
    {
        if (!report.Enough)
        {
            return new[] { report.NotEnoughReason + " Nothing was measured." };
        }

        var lines = new List<string>();
        var clean = true;

        if (Math.Abs(report.LevelDifferenceDb) < SameLevelDb)
        {
            lines.Add("Loudness: same as the original.");
        }
        else
        {
            clean = false;
            var direction = report.LevelDifferenceDb < 0 ? "quieter" : "louder";
            lines.Add($"Loudness: the copy is {Math.Abs(report.LevelDifferenceDb):0.0} dB {direction} than the original.");
        }

        var off = report.Bands.Where(b => Math.Abs(b.DifferenceDb) >= SameBandDb).ToList();
        if (off.Count == 0)
        {
            lines.Add("Tone: every pitch range matches the original.");
        }
        else
        {
            clean = false;
            lines.Add("Tone: " + string.Join(", ", off.Select(b => $"{b.Label} is {Math.Abs(b.DifferenceDb):0.0} dB {(b.DifferenceDb < 0 ? "quieter" : "louder")}")) + ".");
        }

        if (report.Gaps == 0)
        {
            lines.Add("Gaps: none. The sound never stopped.");
        }
        else
        {
            clean = false;
            lines.Add($"Gaps: {report.Gaps} short stops, {report.GapMilliseconds:0} ms in all. These sound like crackles or skips.");
        }

        if (Math.Abs(report.DriftMilliseconds) < SteadyDriftMs)
        {
            lines.Add("Timing: steady.");
        }
        else
        {
            clean = false;
            lines.Add($"Timing: the delay changed by {Math.Abs(report.DriftMilliseconds):0.0} ms in {report.DriftSeconds:0} s. The two clocks differ, so skips will follow.");
        }

        lines.Add($"Similarity: {report.SimilarityDb:0} dB. Above {CleanScoreDb:0} dB means a clean copy.");
        if (report.SimilarityDb < CleanScoreDb)
        {
            clean = false;
        }

        lines.Add(clean
            ? "Verdict: Audora passes the sound on cleanly. If it still sounds different, the cause is after Windows: the device, its driver or Bluetooth."
            : "Verdict: Audora changes the sound. See the lines above.");
        return lines;
    }
}
