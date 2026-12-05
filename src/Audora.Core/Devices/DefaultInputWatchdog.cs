namespace Audora.Core.Devices;

/// <summary>
/// The loop of the microphone guard. It waits while Audora holds the default microphone. If Audora disappears
/// (a crash, or a forced close), it puts the microphone back at once. If Audora gives the microphone back itself,
/// it just leaves.
/// </summary>
public static class DefaultInputWatchdog
{
    /// <param name="guard">The guard that knows what to put back.</param>
    /// <param name="audoraGoneWithin">Waits up to the given milliseconds and says whether Audora has ended.</param>
    /// <returns>The sentence about what was put back, or null when there was nothing to do.</returns>
    public static string? Watch(DefaultInputGuard guard, Func<int, bool> audoraGoneWithin)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(audoraGoneWithin);

        while (guard.IsHolding)
        {
            if (audoraGoneWithin(500))
            {
                return guard.GiveBack();
            }
        }

        return null;
    }
}
