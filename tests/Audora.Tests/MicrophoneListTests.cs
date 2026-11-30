using Audora.Core.Devices;

namespace Audora.Tests;

public class MicrophoneListTests
{
    private static AudioDeviceInfo Mic(string name, DeviceStatus status) =>
        new("id-" + name, name, ConnectionType.Unknown, status, false);

    [Fact]
    public void NothingToReportGivesAnEmptyText()
    {
        Assert.Equal(string.Empty, MicrophoneList.DescribeUnavailable(Array.Empty<AudioDeviceInfo>()));
        Assert.Equal(
            string.Empty,
            MicrophoneList.DescribeUnavailable(new[] { Mic("A", DeviceStatus.Active), Mic("B", DeviceStatus.NotPresent) }));
    }

    [Fact]
    public void ATurnedOffMicrophoneIsExplained()
    {
        var text = MicrophoneList.DescribeUnavailable(new[] { Mic("Stereo Mix (Realtek(R) Audio)", DeviceStatus.Disabled) });

        Assert.Contains("Stereo Mix (Realtek(R) Audio) is turned off in Windows.", text);
        Assert.Contains("Audora does not change these.", text);
    }

    [Fact]
    public void AnUnpluggedMicrophoneIsExplained()
    {
        var text = MicrophoneList.DescribeUnavailable(new[] { Mic("Microphone (Realtek(R) Audio)", DeviceStatus.Unplugged) });

        Assert.Contains("Microphone (Realtek(R) Audio) has nothing plugged in.", text);
    }

    [Fact]
    public void SeveralMicrophonesAreListedInOrder()
    {
        var text = MicrophoneList.DescribeUnavailable(
            new[] { Mic("One", DeviceStatus.Disabled), Mic("Two", DeviceStatus.Unplugged), Mic("Three", DeviceStatus.Active) });

        Assert.StartsWith("Not usable now: One is turned off in Windows. Two has nothing plugged in.", text);
        Assert.DoesNotContain("Three", text);
    }
}
