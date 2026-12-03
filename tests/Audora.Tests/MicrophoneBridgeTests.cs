using Audora.Core.Audio;

namespace Audora.Tests;

public class MicrophoneBridgeTests
{
    [Fact]
    public void ABridgeStartsWithTheStudioEngineAndFullStrength()
    {
        using var bridge = new MicrophoneBridge("mic", "cable");

        Assert.Equal("Studio", bridge.Engine);
        Assert.Equal("Studio", bridge.ActiveEngine);
        Assert.Equal(1f, bridge.Strength);
        Assert.False(bridge.IsRunning);
        Assert.Null(bridge.EngineNote);
    }

    [Fact]
    public void TheEngineAndStrengthAreReadSafely()
    {
        using var bridge = new MicrophoneBridge("mic", "cable");

        bridge.Engine = "standard";
        bridge.Strength = 2.5f;
        Assert.Equal("Standard", bridge.Engine);
        Assert.Equal(1f, bridge.Strength);

        bridge.Strength = -1f;
        Assert.Equal(0f, bridge.Strength);

        bridge.Strength = float.NaN;
        Assert.Equal(1f, bridge.Strength);

        bridge.Engine = "nonsense";
        Assert.Equal("Studio", bridge.Engine);
    }

    [Fact]
    public void TheCableItselfIsRefusedAsAMicrophone()
    {
        using var bridge = new MicrophoneBridge("same-id", "SAME-ID");

        var error = bridge.Start();

        Assert.Equal("Choose your real microphone, not the cable.", error);
        Assert.False(bridge.IsRunning);
    }

    [Fact]
    public void AnUnknownMicrophoneGivesAPlainReasonAndDoesNotThrow()
    {
        using var bridge = new MicrophoneBridge("no-such-microphone", "no-such-cable");

        var error = bridge.Start();

        Assert.False(string.IsNullOrWhiteSpace(error));
        Assert.False(bridge.IsRunning);
    }

    [Fact]
    public void AClosedBridgeWillNotStart()
    {
        var bridge = new MicrophoneBridge("mic", "cable");
        bridge.Dispose();

        Assert.Equal("The bridge is closed.", bridge.Start());
    }

    [Fact]
    public void StoppingABridgeThatNeverStartedIsSafe()
    {
        using var bridge = new MicrophoneBridge("mic", "cable");

        bridge.Stop();
        bridge.Stop();

        Assert.False(bridge.IsRunning);
    }
}
