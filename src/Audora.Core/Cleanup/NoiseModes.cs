namespace Audora.Core.Cleanup;

/// <summary>When noise removal cleans the sound that one device plays.</summary>
public enum NoiseMode
{
    Off,
    DuringCalls,
    Always,
}

/// <summary>
/// Turns the two saved flags of a device (noise removal on, only during calls) into one plain choice and back,
/// and holds the words for it. Nothing here touches audio.
/// </summary>
public static class NoiseModes
{
    public static NoiseMode From(bool noiseRemoval, bool onlyInCalls) =>
        !noiseRemoval ? NoiseMode.Off : onlyInCalls ? NoiseMode.DuringCalls : NoiseMode.Always;

    public static bool IsOn(NoiseMode mode) => mode != NoiseMode.Off;

    /// <summary>Whether cleaning waits for a call app. Off keeps the earlier answer, so switching back on remembers it.</summary>
    public static bool OnlyInCalls(NoiseMode mode, bool previous) => mode switch
    {
        NoiseMode.DuringCalls => true,
        NoiseMode.Always => false,
        _ => previous,
    };

    public static string Label(NoiseMode mode) => mode switch
    {
        NoiseMode.Off => "Off",
        NoiseMode.DuringCalls => "During calls",
        _ => "Always",
    };

    public static string Hint(NoiseMode mode) => mode switch
    {
        NoiseMode.Off => "Nothing is cleaned on this device.",
        NoiseMode.DuringCalls => "Cleans only while a call app (Teams, Zoom, Meet, Discord and similar) is in front, so music is never touched.",
        _ => "Cleans everything this device plays, music included. Songs and videos can sound dull or thin.",
    };

    /// <summary>The engine a playback device uses. Devices start with Standard because Studio uses much more of the processor.</summary>
    public static string EngineForOutput(string? value) =>
        string.Equals(value?.Trim(), NoiseEngines.Studio, StringComparison.OrdinalIgnoreCase)
            ? NoiseEngines.Studio
            : NoiseEngines.Standard;

    public static string EngineHint(string engine) =>
        EngineForOutput(engine) == NoiseEngines.Studio
            ? "Studio (DeepFilterNet3): the cleanest. For stereo sound it uses about 40% of one processor core for this device and adds 40 ms."
            : "Standard (RNNoise): light on the processor, adds 20 ms.";
}
