using Audora.Core.Devices;
using Audora.Core.Diagnostics;

namespace Audora.Tests;

/// <summary>A Bluetooth headset in call mode plays mono and sounds thin. The scan says so only when it matters.</summary>
public class ScanCallModeTests
{
    private static AudioDeviceInfo Bluetooth(string name, bool isDefault = false, DeviceStatus status = DeviceStatus.Active) =>
        new("id-" + name, name, ConnectionType.Bluetooth, status, isDefault);

    private static IReadOnlyList<ScanFinding> Run(params AudioDeviceInfo[] outputs) =>
        ScanEvaluator.Evaluate(new ScanInput(
            Array.Empty<ServiceSnapshot>(),
            outputs,
            Array.Empty<AudioDeviceInfo>()));

    private static List<ScanFinding> CallModeFindings(params AudioDeviceInfo[] outputs) =>
        Run(outputs).Where(f => f.Level == ScanLevel.Warning && f.Title.Contains("call", StringComparison.OrdinalIgnoreCase)).ToList();

    [Fact]
    public void OnlyTheCallProfileIsAWarning()
    {
        var findings = CallModeFindings(Bluetooth("Headset (MT Hands-Free)", isDefault: true));

        var finding = Assert.Single(findings);
        Assert.Contains("only the call profile", finding.Title);
        Assert.Contains("mono", finding.Detail);
    }

    [Fact]
    public void TheCallProfileAsDefaultWithAStereoEntryNamesTheStereoEntry()
    {
        var findings = CallModeFindings(
            Bluetooth("Headset (MT Hands-Free)", isDefault: true),
            Bluetooth("Headphones (MT Stereo)"));

        var finding = Assert.Single(findings);
        Assert.Contains("default in call mode", finding.Title);
        Assert.Contains("Headphones (MT Stereo)", finding.Detail);
    }

    [Fact]
    public void AStereoDefaultNeedsNoWarning()
    {
        var findings = CallModeFindings(
            Bluetooth("Headset (MT Hands-Free)"),
            Bluetooth("Headphones (MT Stereo)", isDefault: true));

        Assert.Empty(findings);
    }

    [Fact]
    public void AnOutputThatIsNotBluetoothIsIgnored()
    {
        var wired = new AudioDeviceInfo("id", "Headset (USB Hands-Free)", ConnectionType.Usb, DeviceStatus.Active, true);

        Assert.Empty(CallModeFindings(wired));
    }

    [Fact]
    public void ADisconnectedHeadsetIsIgnored()
    {
        var findings = CallModeFindings(Bluetooth("Headset (MT Hands-Free)", status: DeviceStatus.NotPresent));

        Assert.Empty(findings);
    }

    [Fact]
    public void TheHeadsetNameIsTakenFromBetweenTheBrackets()
    {
        Assert.Equal("MT", ScanEvaluator.BaseName("Headset (MT Hands-Free)"));
        Assert.Equal("boAt Stone 1000", ScanEvaluator.BaseName("Headset (boAt Stone 1000 Hands-Free)"));
        Assert.Equal(string.Empty, ScanEvaluator.BaseName("Hands-Free"));
    }
}
