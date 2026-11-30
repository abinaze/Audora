namespace Audora.Core.Devices;

/// <summary>Plain words about microphones that Windows knows about but cannot use right now.</summary>
public static class MicrophoneList
{
    /// <summary>One short paragraph, or an empty text when there is nothing to say. Only turned-off and unplugged devices count.</summary>
    public static string DescribeUnavailable(IEnumerable<AudioDeviceInfo> devices)
    {
        ArgumentNullException.ThrowIfNull(devices);

        var parts = new List<string>();
        foreach (var device in devices)
        {
            if (device.Status == DeviceStatus.Disabled)
            {
                parts.Add($"{device.Name} is turned off in Windows.");
            }
            else if (device.Status == DeviceStatus.Unplugged)
            {
                parts.Add($"{device.Name} has nothing plugged in.");
            }
        }

        return parts.Count == 0 ? string.Empty : "Not usable now: " + string.Join(" ", parts) + " Audora does not change these.";
    }
}
