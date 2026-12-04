namespace Audora.Core.Audio;

/// <summary>
/// The sentence shown after a microphone test. When only silence arrived and Windows says the microphone is muted,
/// it names that cause instead of listing guesses. It only reports; it never changes the mute.
/// </summary>
public static class MicrophoneLevelText
{
    public const string MutedInWindows =
        "Windows has this microphone muted, so only silence arrived. Unmute it in Windows sound settings, "
        + "or press Unmute on the Health page after Scan now, then test again.";

    public static string Describe(MicrophoneVerdict verdict, bool? mutedInWindows) =>
        verdict == MicrophoneVerdict.Silent && mutedInWindows == true
            ? MutedInWindows
            : MicrophoneCheck.Describe(verdict);
}
