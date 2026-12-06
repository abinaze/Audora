using System.Runtime.InteropServices;
using Audora.Core.Audio;
using Audora.Core.Devices;

namespace Audora.Tests;

public class CablePlaybackTests
{
    [Fact]
    public void ThePlaybackSideOfACableIsNeverAPlaceToPlaySound()
    {
        Assert.True(VirtualCable.IsCablePlayback("CABLE Input (VB-Audio Virtual Cable)"));
        Assert.True(VirtualCable.IsCablePlayback("CABLE In 16ch (VB-Audio Virtual Cable)"));
        Assert.True(VirtualCable.IsCablePlayback("CABLE-A Input (VB-Audio Cable A)"));
        Assert.True(VirtualCable.IsCablePlayback("Hi-Fi Cable Input (VB-Audio Hi-Fi Cable)"));
    }

    [Fact]
    public void OrdinaryDevicesAndTheCableMicrophoneAreNotCablePlayback()
    {
        Assert.False(VirtualCable.IsCablePlayback("Speakers (Realtek(R) Audio)"));
        Assert.False(VirtualCable.IsCablePlayback("Headphones (OPPO Enco Air3 Pro)"));
        Assert.False(VirtualCable.IsCablePlayback("CABLE Output (VB-Audio Virtual Cable)"));
        Assert.False(VirtualCable.IsCablePlayback(null));
        Assert.False(VirtualCable.IsCablePlayback("  "));
    }

    [Fact]
    public void AWindowsNumberPrefixStillMatches()
    {
        Assert.True(VirtualCable.IsCablePlayback("2- CABLE In 16ch (VB-Audio Virtual Cable)"));
    }

    [Fact]
    public void ABusyCableIsExplainedInPlainWords()
    {
        var busy = new COMException("HRESULT: 0x8889000A", unchecked((int)0x8889000A));

        var text = BridgeText.Failure(busy, busy.Message);

        Assert.Contains("cable is busy", text);
        Assert.Contains("CABLE In 16ch", text);
        Assert.DoesNotContain("0x8889000A", text);
    }

    [Fact]
    public void AnUnpluggedDeviceIsExplainedInPlainWords()
    {
        var gone = new COMException("HRESULT: 0x88890004", unchecked((int)0x88890004));

        Assert.Contains("unplugged", BridgeText.Failure(gone, gone.Message));
    }

    [Fact]
    public void AnUnknownFailureKeepsWindowsOwnWords()
    {
        var other = new InvalidOperationException("Something else.");

        Assert.Equal("Windows could not start the bridge: Something else.", BridgeText.Failure(other, other.Message));
    }
}
