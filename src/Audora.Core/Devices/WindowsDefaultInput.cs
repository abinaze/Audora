using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace Audora.Core.Devices;

/// <summary>The real Windows default microphones, read with Core Audio and changed with the same call as the default output.</summary>
public sealed class WindowsDefaultInput : IDefaultInputDevices
{
    public string? GetDefault(InputRole role)
    {
        using var enumerator = new MMDeviceEnumerator();
        try
        {
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, ToRole(role));
            return device.ID;
        }
        catch (COMException)
        {
            return null;
        }
    }

    public void SetDefault(string deviceId, InputRole role) => DefaultDeviceSwitcher.SetDefaultRole(deviceId, (int)role);

    public bool IsActive(string deviceId)
    {
        using var enumerator = new MMDeviceEnumerator();
        try
        {
            using var device = enumerator.GetDevice(deviceId);
            return device.State == DeviceState.Active;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static Role ToRole(InputRole role) => role switch
    {
        InputRole.Console => Role.Console,
        InputRole.Multimedia => Role.Multimedia,
        _ => Role.Communications,
    };
}
