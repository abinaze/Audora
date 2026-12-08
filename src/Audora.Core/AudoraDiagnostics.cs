namespace Audora.Core;

/// <summary>
/// Lets code that must carry on after a failure say what it ignored. Each place reports only the first time, so the
/// log is never flooded. It never throws, and it does nothing until the app has pointed <see cref="Sink"/> at its log.
/// </summary>
public static class AudoraDiagnostics
{
    private static readonly object Gate = new();
    private static readonly HashSet<string> Seen = new(StringComparer.Ordinal);

    /// <summary>Where messages go. The app points this at its log. Null means nobody is listening.</summary>
    public static Action<string>? Sink { get; set; }

    public static void Report(string where, Exception exception)
    {
        try
        {
            var sink = Sink;
            if (sink is null || exception is null)
            {
                return;
            }

            lock (Gate)
            {
                if (!Seen.Add(where))
                {
                    return;
                }
            }

            sink($"A problem was ignored in {where}: {exception.GetType().Name}: {exception.Message.Trim()}");
        }
        catch (Exception)
        {
            // Reporting must never be the reason something fails.
        }
    }
}
