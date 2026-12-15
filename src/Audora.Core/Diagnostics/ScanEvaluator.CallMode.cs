using Audora.Core.Devices;

namespace Audora.Core.Diagnostics;

public static partial class ScanEvaluator
{
    /// <summary>The word Windows puts in the name of a Bluetooth headset's call profile.</summary>
    private const string CallModeWord = "Hands-Free";

    /// <summary>
    /// A Bluetooth headset can play in two ways. Music uses the stereo profile. Calls use the call profile (Hands-Free),
    /// which is mono and sounds thin. This reports when the call profile is all there is, or is the one Windows plays on.
    /// </summary>
    private static void CheckBluetoothCallMode(IReadOnlyList<AudioDeviceInfo> renderDevices, List<ScanFinding> findings)
    {
        var bluetooth = renderDevices
            .Where(d => d.Status == DeviceStatus.Active && d.ConnectionType == ConnectionType.Bluetooth)
            .ToList();

        foreach (var call in bluetooth.Where(IsCallMode))
        {
            var baseName = BaseName(call.Name);
            var stereo = baseName.Length == 0
                ? null
                : bluetooth.FirstOrDefault(d => !IsCallMode(d) && d.Name.Contains(baseName, StringComparison.OrdinalIgnoreCase));

            if (stereo is null)
            {
                findings.Add(new ScanFinding(ScanLevel.Warning, OutputsArea, $"{call.Name} offers only the call profile",
                    "The call profile is mono and sounds thin. Close apps that use the headset microphone, " +
                    "or switch the headset off and on, so Windows can offer stereo sound."));
            }
            else if (call.IsDefault)
            {
                findings.Add(new ScanFinding(ScanLevel.Warning, OutputsArea, $"{call.Name} is the Windows default in call mode",
                    $"The call profile is mono and sounds thin. Choose {stereo.Name} as the default for better sound."));
            }
        }
    }

    public static bool IsCallMode(AudioDeviceInfo device) =>
        device.Name.Contains(CallModeWord, StringComparison.OrdinalIgnoreCase);

    /// <summary>The headset's own name: "Headset (MT Hands-Free)" gives "MT".</summary>
    public static string BaseName(string deviceName)
    {
        var open = deviceName.IndexOf('(');
        var close = deviceName.LastIndexOf(')');
        var inner = open >= 0 && close > open ? deviceName[(open + 1)..close] : deviceName;
        return inner.Replace(CallModeWord, string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
    }
}
