using System.Diagnostics;
using System.Threading;
using Audora.Core.Devices;

namespace Audora.App.Infrastructure;

/// <summary>
/// The microphone guard: this same program, started as AudoraGuard.exe with --guard and the id of the running Audora.
/// It has no window. While Audora holds the Windows default microphone it watches Audora, and if Audora is closed
/// by force or crashes, it puts the default microphone back at once. It leaves by itself when Audora gives the
/// microphone back. Its name differs from Audora.exe, so closing Audora.exe by name does not stop it.
/// </summary>
internal static class GuardMode
{
    public static void Run(string[] args)
    {
        var index = Array.FindIndex(args, a => string.Equals(a, "--guard", StringComparison.OrdinalIgnoreCase));
        if (index < 0 || index + 1 >= args.Length || !int.TryParse(args[index + 1], out var parentId))
        {
            return;
        }

        // One guard for each running Audora.
        using var mutex = new Mutex(true, @"Local\Audora.Guard." + parentId, out var first);
        if (!first)
        {
            return;
        }

        Process? parent = null;
        try
        {
            parent = Process.GetProcessById(parentId);
        }
        catch (Exception)
        {
            // Audora is already gone, so the microphone goes back at once.
        }

        var guard = new DefaultInputGuard(new WindowsDefaultInput());
        var message = DefaultInputWatchdog.Watch(guard, milliseconds => parent is null || parent.WaitForExit(milliseconds));
        if (message is not null)
        {
            Log.Info("Audora closed unexpectedly. " + message);
        }

        parent?.Dispose();
    }
}
