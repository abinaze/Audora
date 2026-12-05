using System.Diagnostics;
using System.IO;

namespace Audora.App.Infrastructure;

/// <summary>Starts the microphone guard. If that is not possible, Audora still puts the microphone back at its next start.</summary>
internal static class GuardLauncher
{
    /// <summary>Returns null when the guard was started, or a plain sentence saying why not.</summary>
    public static string? Start()
    {
        try
        {
            var self = Environment.ProcessPath;
            if (string.IsNullOrEmpty(self))
            {
                return "The microphone guard could not start, so the microphone is put back the next time Audora starts.";
            }

            var guard = Path.Combine(AppContext.BaseDirectory, "AudoraGuard.exe");
            if (!File.Exists(guard))
            {
                // Installed copies get it when they are built. A portable or development copy makes it here.
                File.Copy(self, guard);
            }

            Process.Start(new ProcessStartInfo(guard, "--guard " + Environment.ProcessId)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            })?.Dispose();
            return null;
        }
        catch (Exception ex)
        {
            return "The microphone guard could not start (" + ex.Message.Trim() + "), so the microphone is put back the next time Audora starts.";
        }
    }
}
