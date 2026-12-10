namespace Audora.Core.Diagnostics;

public enum ChannelVerdict
{
    Matches,
    MonoMix,
    LeaksToOtherSide,
    ExpectedSideSilent,
    Unbalanced,
    NoSignal
}

/// <summary>
/// Judges the left and right peak levels Windows measured at a device while a test tone played.
/// This is the digital signal at the device. It cannot see the driver, the Bluetooth link or the speaker after it.
/// </summary>
public static class ChannelCheck
{
    /// <summary>Below this a side counts as silent (about -54 dB).</summary>
    public const float Silent = 0.002f;

    /// <summary>The other side may be this fraction of the playing side before it counts as a leak (about -20 dB).</summary>
    public const float LeakRatio = 0.1f;

    /// <summary>Two sides playing the same tone may differ by this much before it counts as unbalanced (about -6 dB).</summary>
    public const float BalanceRatio = 0.5f;

    /// <summary>A one-sided tone that measures this similar on both sides (within about 1 dB) is a mono mix.</summary>
    public const float MonoRatio = 0.9f;

    public static ChannelVerdict Judge(ToneChannel expected, float left, float right)
    {
        if (Math.Max(left, right) < Silent)
        {
            return ChannelVerdict.NoSignal;
        }

        switch (expected)
        {
            case ToneChannel.Left:
                return JudgeOneSide(left, right);

            case ToneChannel.Right:
                return JudgeOneSide(right, left);

            default:
                if (left < Silent || right < Silent)
                {
                    return ChannelVerdict.ExpectedSideSilent;
                }

                return Math.Min(left, right) < Math.Max(left, right) * BalanceRatio
                    ? ChannelVerdict.Unbalanced
                    : ChannelVerdict.Matches;
        }
    }

    private static ChannelVerdict JudgeOneSide(float playing, float other)
    {
        if (playing < Silent)
        {
            return ChannelVerdict.ExpectedSideSilent;
        }

        if (other >= Silent && Math.Min(playing, other) / Math.Max(playing, other) >= MonoRatio)
        {
            return ChannelVerdict.MonoMix;
        }

        return other > playing * LeakRatio ? ChannelVerdict.LeaksToOtherSide : ChannelVerdict.Matches;
    }

    public static string Describe(ChannelVerdict verdict) => verdict switch
    {
        ChannelVerdict.Matches =>
            "Matches the test. If it still sounds wrong, the cause is after Windows: the driver, the Bluetooth link or the headphones.",
        ChannelVerdict.MonoMix =>
            "Left and right came out the same, so they are mixed into mono. Check Windows Mono audio and Audio enhancements. Audora changes neither.",
        ChannelVerdict.LeaksToOtherSide =>
            "Sound also came out on the other side, so something mixes left and right before the device: an app, a Windows setting or a sound profile.",
        ChannelVerdict.ExpectedSideSilent =>
            "No sound was measured on the expected side.",
        ChannelVerdict.Unbalanced =>
            "The two sides measured clearly different levels.",
        _ =>
            "No signal was measured during the tone. The device may be muted, in use by another app, or not receiving sound."
    };
}
