namespace Audora.Core.Devices;

/// <summary>Plain words about microphones that Windows knows about but cannot use right now.</summary>
public static class MicrophoneList
{
    private const int NamedLimit = 3;

    /// <summary>
    /// One short paragraph, or an empty text when there is nothing to say. Only turned-off and unplugged devices count.
    /// A few devices are named. Many unplugged ones (old headsets, for example) are only counted.
    /// </summary>
    public static string DescribeUnavailable(IEnumerable<AudioDeviceInfo> devices)
    {
        ArgumentNullException.ThrowIfNull(devices);

        var turnedOff = new List<string>();
        var unplugged = new List<string>();
        var inOrder = new List<string>();
        foreach (var device in devices)
        {
            if (device.Status == DeviceStatus.Disabled)
            {
                turnedOff.Add(device.Name);
                inOrder.Add($"{device.Name} is turned off in Windows.");
            }
            else if (device.Status == DeviceStatus.Unplugged)
            {
                unplugged.Add(device.Name);
                inOrder.Add($"{device.Name} has nothing plugged in.");
            }
        }

        if (inOrder.Count == 0)
        {
            return string.Empty;
        }

        if (inOrder.Count <= NamedLimit)
        {
            return "Not usable now: " + string.Join(" ", inOrder) + " Audora does not change these.";
        }

        var parts = turnedOff.Select(name => $"{name} is turned off in Windows.").ToList();
        if (unplugged.Count > 0)
        {
            parts.Add(unplugged.Count == 1
                ? $"{unplugged[0]} has nothing plugged in."
                : $"{unplugged.Count} microphones have nothing plugged in.");
        }

        return "Not usable now: " + string.Join(" ", parts) + " Audora does not change these.";
    }
}
