using System.Text.RegularExpressions;

namespace Audora.Core.Devices;

/// <summary>One virtual cable: the output that apps play into, and the microphone that other apps record from.</summary>
public sealed record CablePair(string Pair, string RenderId, string CaptureId, string CaptureName);

/// <summary>Finds virtual audio cables by name, such as VB-CABLE, and picks one that is free to use.</summary>
public static class VirtualCable
{
    private static readonly Regex Pattern = new(
        @"^(?:\d+-\s*)?(?<pair>CABLE(?:-[A-D])?|Hi-Fi Cable)\s+(?<dir>Input|Output)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // The plain cable comes last, because Full control uses it first.
    private static readonly string[] Order = { "CABLE-A", "CABLE-B", "CABLE-C", "CABLE-D", "HI-FI CABLE", "CABLE" };

    /// <summary>True for a cable's microphone side, which must never be offered as a real microphone.</summary>
    public static bool IsCableMicrophone(string? name) =>
        MatchName(name) is { Success: true } match && match.Groups["dir"].Value.Equals("Output", StringComparison.OrdinalIgnoreCase);

    /// <summary>The cables whose two sides are both active, best first.</summary>
    public static IReadOnlyList<CablePair> FindPairs(IEnumerable<AudioDeviceInfo> render, IEnumerable<AudioDeviceInfo> capture)
    {
        ArgumentNullException.ThrowIfNull(render);
        ArgumentNullException.ThrowIfNull(capture);

        var inputs = new Dictionary<string, AudioDeviceInfo>();
        foreach (var device in render.Where(d => d.Status == DeviceStatus.Active))
        {
            if (MatchName(device.Name) is { Success: true } match && match.Groups["dir"].Value.Equals("Input", StringComparison.OrdinalIgnoreCase))
            {
                inputs.TryAdd(match.Groups["pair"].Value.ToUpperInvariant(), device);
            }
        }

        var pairs = new List<CablePair>();
        var seen = new HashSet<string>();
        foreach (var device in capture.Where(d => d.Status == DeviceStatus.Active))
        {
            if (MatchName(device.Name) is not { Success: true } match || !match.Groups["dir"].Value.Equals("Output", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var key = match.Groups["pair"].Value.ToUpperInvariant();
            if (inputs.TryGetValue(key, out var input) && seen.Add(key))
            {
                pairs.Add(new CablePair(key, input.Id, device.Id, device.Name));
            }
        }

        return pairs.OrderBy(p => Rank(p.Pair)).ToList();
    }

    /// <summary>The first cable that is not the one Full control uses, or null.</summary>
    public static CablePair? Choose(IReadOnlyList<CablePair> pairs, string? avoidRenderId)
    {
        ArgumentNullException.ThrowIfNull(pairs);
        return pairs.FirstOrDefault(p => !string.Equals(p.RenderId, avoidRenderId, StringComparison.OrdinalIgnoreCase));
    }

    private static readonly Regex PlaybackPattern = new(
        @"^(?:\d+-\s*)?(?:CABLE(?:-[A-D])?|Hi-Fi Cable)\s+(?:Input|In\s+16ch)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>True for the playback side of a virtual cable, such as CABLE Input or CABLE In 16ch. It is never a place to play sound.</summary>
    public static bool IsCablePlayback(string? name) =>
        !string.IsNullOrWhiteSpace(name) && PlaybackPattern.IsMatch(name.Trim());

    private static Match? MatchName(string? name) => string.IsNullOrWhiteSpace(name) ? null : Pattern.Match(name.Trim());

    private static int Rank(string pair)
    {
        var index = Array.IndexOf(Order, pair);
        return index < 0 ? Order.Length : index;
    }
}
