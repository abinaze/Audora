using Audora.Core.Devices;

namespace Audora.Tests;

public class MicrophoneListManyTests
{
    private static AudioDeviceInfo Mic(string name, DeviceStatus status) =>
        new("id-" + name, name, ConnectionType.Unknown, status, false);

    [Fact]
    public void ManyUnpluggedMicrophonesAreOnlyCounted()
    {
        var devices = new List<AudioDeviceInfo> { Mic("Stereo Mix (Realtek(R) Audio)", DeviceStatus.Disabled) };
        for (var i = 1; i <= 6; i++)
        {
            devices.Add(Mic("Headset " + i + " Hands-Free", DeviceStatus.Unplugged));
        }

        var text = MicrophoneList.DescribeUnavailable(devices);

        Assert.Contains("Stereo Mix (Realtek(R) Audio) is turned off in Windows.", text);
        Assert.Contains("6 microphones have nothing plugged in.", text);
        Assert.DoesNotContain("Headset 1", text);
        Assert.EndsWith("Audora does not change these.", text);
    }

    [Fact]
    public void ThreeDevicesAreStillNamedOneByOne()
    {
        var text = MicrophoneList.DescribeUnavailable(new[]
        {
            Mic("One", DeviceStatus.Unplugged),
            Mic("Two", DeviceStatus.Unplugged),
            Mic("Three", DeviceStatus.Disabled),
        });

        Assert.StartsWith("Not usable now: One has nothing plugged in. Two has nothing plugged in. Three is turned off in Windows.", text);
    }
}
