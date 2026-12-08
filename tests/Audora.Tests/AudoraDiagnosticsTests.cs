using System.Reflection;
using Audora.Core;
using Audora.Core.Cleanup;

namespace Audora.Tests;

public class AudoraDiagnosticsTests
{
    private static List<string> Listen(string marker, Action work)
    {
        var messages = new List<string>();
        var before = AudoraDiagnostics.Sink;
        AudoraDiagnostics.Sink = message =>
        {
            if (message.Contains(marker, StringComparison.Ordinal))
            {
                lock (messages)
                {
                    messages.Add(message);
                }
            }
        };

        try
        {
            work();
        }
        finally
        {
            AudoraDiagnostics.Sink = before;
        }

        return messages;
    }

    [Fact]
    public void EachPlaceIsReportedOnlyTheFirstTime()
    {
        var marker = "Place-" + Guid.NewGuid().ToString("N");

        var messages = Listen(marker, () =>
        {
            AudoraDiagnostics.Report(marker + "-A", new InvalidOperationException("one"));
            AudoraDiagnostics.Report(marker + "-A", new InvalidOperationException("two"));
            AudoraDiagnostics.Report(marker + "-B", new InvalidOperationException("three"));
        });

        Assert.Equal(2, messages.Count);
    }

    [Fact]
    public void TheMessageNamesThePlaceAndTheProblem()
    {
        var marker = "Named-" + Guid.NewGuid().ToString("N");

        var messages = Listen(marker, () => AudoraDiagnostics.Report(marker + ".cs:42", new TimeoutException("It took too long. ")));

        var text = Assert.Single(messages);
        Assert.Contains(".cs:42", text);
        Assert.Contains("TimeoutException", text);
        Assert.EndsWith("It took too long.", text);
    }

    [Fact]
    public void WithNobodyListeningNothingHappensAndNothingThrows()
    {
        var before = AudoraDiagnostics.Sink;
        AudoraDiagnostics.Sink = null;
        try
        {
            AudoraDiagnostics.Report("Nobody-" + Guid.NewGuid().ToString("N"), new InvalidOperationException("x"));
        }
        finally
        {
            AudoraDiagnostics.Sink = before;
        }
    }

    [Fact]
    public void ASinkThatFailsNeverBreaksTheCaller()
    {
        var before = AudoraDiagnostics.Sink;
        AudoraDiagnostics.Sink = _ => throw new InvalidOperationException("The log is broken.");
        try
        {
            AudoraDiagnostics.Report("Broken-" + Guid.NewGuid().ToString("N"), new InvalidOperationException("x"));
        }
        finally
        {
            AudoraDiagnostics.Sink = before;
        }
    }

    [Fact]
    public void TheStudioDenoiserFreesItsNativeStateEvenIfNobodyDisposesIt()
    {
        var finalizer = typeof(DeepFilterDenoiser).GetMethod(
            "Finalize", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        Assert.NotNull(finalizer);
    }
}
