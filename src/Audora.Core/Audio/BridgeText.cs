namespace Audora.Core.Audio;

/// <summary>Plain words for the state of the microphone bridge on the Microphone page.</summary>
public static class BridgeText
{
    public const string NoCable =
        "No virtual cable was found. Install the free VB-CABLE from vb-audio.com/Cable, then restart Windows.";

    public const string CableBusy =
        "Full control already uses your only cable. Turn Full control off, or add a second cable, to send the cleaned microphone to other apps.";

    /// <summary>The sentence shown when Windows refuses to start the bridge, with the common causes in plain words.</summary>
    public static string Failure(Exception exception, string text)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception.HResult switch
        {
            unchecked((int)0x8889000A) => "The cable is busy. Another app, or another device of the same cable such as CABLE In 16ch, is using it. Close it and try again.",
            unchecked((int)0x88890004) => "The microphone or the cable was unplugged or changed. The bridge starts again when it is back.",
            _ => "Windows could not start the bridge: " + text,
        };
    }

    /// <summary>One short paragraph about the bridge. <paramref name="error"/> wins over everything else.</summary>
    public static string Describe(
        bool cableFound,
        bool cableBusy,
        bool enabled,
        bool audoraOn,
        bool running,
        string? microphone,
        string? engine,
        string? cableMicrophoneName,
        string? error)
    {
        if (!string.IsNullOrWhiteSpace(error))
        {
            return error;
        }

        if (!cableFound)
        {
            return NoCable;
        }

        if (cableBusy)
        {
            return CableBusy;
        }

        if (!enabled)
        {
            return "Off. Switch it on to send your cleaned microphone to other apps.";
        }

        if (!audoraOn)
        {
            return "Waiting. It runs while Audora is on.";
        }

        if (!running)
        {
            return "Starting.";
        }

        var name = string.IsNullOrWhiteSpace(microphone) ? "Your microphone" : microphone.Trim();
        var how = string.IsNullOrWhiteSpace(engine) ? "cleaned" : $"cleaned with {engine.Trim()}";
        var choose = string.IsNullOrWhiteSpace(cableMicrophoneName) ? "the cable's microphone" : $"\"{cableMicrophoneName.Trim()}\"";
        return $"Running. {name} is {how} and sent to other apps. In your call or recording app, choose {choose} as the microphone.";
    }
}
