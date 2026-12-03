using Audora.Core.Audio;
using Audora.Core.Devices;
using Audora.Core.Settings;

namespace Audora.Tests;

public class VirtualCableTests
{
    private static AudioDeviceInfo Device(string id, string name, DeviceStatus status = DeviceStatus.Active) =>
        new(id, name, ConnectionType.Unknown, status, false);

    [Fact]
    public void ThePlainCableIsFoundFromItsTwoSides()
    {
        var render = new[] { Device("r1", "CABLE Input (VB-Audio Virtual Cable)"), Device("r2", "CABLE In 16ch (VB-Audio Virtual Cable)") };
        var capture = new[] { Device("c1", "CABLE Output (VB-Audio Virtual Cable)"), Device("c2", "Microphone Array (Realtek(R) Audio)") };

        var pairs = VirtualCable.FindPairs(render, capture);

        var pair = Assert.Single(pairs);
        Assert.Equal("CABLE", pair.Pair);
        Assert.Equal("r1", pair.RenderId);
        Assert.Equal("c1", pair.CaptureId);
        Assert.Equal("CABLE Output (VB-Audio Virtual Cable)", pair.CaptureName);
    }

    [Fact]
    public void ACableWithOnlyOneSideIsNotAPair()
    {
        var pairs = VirtualCable.FindPairs(
            new[] { Device("r1", "CABLE Input (VB-Audio Virtual Cable)") },
            new[] { Device("c1", "Microphone Array (Realtek(R) Audio)") });

        Assert.Empty(pairs);
    }

    [Fact]
    public void ACableThatIsNotActiveIsIgnored()
    {
        var pairs = VirtualCable.FindPairs(
            new[] { Device("r1", "CABLE Input (VB-Audio Virtual Cable)", DeviceStatus.Disabled) },
            new[] { Device("c1", "CABLE Output (VB-Audio Virtual Cable)") });

        Assert.Empty(pairs);
    }

    [Fact]
    public void SecondCablesComeBeforeThePlainCable()
    {
        var render = new[]
        {
            Device("r1", "CABLE Input (VB-Audio Virtual Cable)"),
            Device("rb", "CABLE-B Input (VB-Audio Cable B)"),
            Device("ra", "CABLE-A Input (VB-Audio Cable A)"),
        };
        var capture = new[]
        {
            Device("c1", "CABLE Output (VB-Audio Virtual Cable)"),
            Device("cb", "CABLE-B Output (VB-Audio Cable B)"),
            Device("ca", "CABLE-A Output (VB-Audio Cable A)"),
        };

        var pairs = VirtualCable.FindPairs(render, capture);

        Assert.Equal(new[] { "CABLE-A", "CABLE-B", "CABLE" }, pairs.Select(p => p.Pair).ToArray());
    }

    [Fact]
    public void ADuplicateNamePrefixFromWindowsStillMatches()
    {
        var pairs = VirtualCable.FindPairs(
            new[] { Device("r1", "2- CABLE Input (VB-Audio Virtual Cable)") },
            new[] { Device("c1", "2- CABLE Output (VB-Audio Virtual Cable)") });

        Assert.Single(pairs);
    }

    [Fact]
    public void TheCableFullControlUsesIsSkipped()
    {
        var render = new[] { Device("r1", "CABLE Input (VB-Audio Virtual Cable)") };
        var capture = new[] { Device("c1", "CABLE Output (VB-Audio Virtual Cable)") };
        var pairs = VirtualCable.FindPairs(render, capture);

        Assert.NotNull(VirtualCable.Choose(pairs, null));
        Assert.NotNull(VirtualCable.Choose(pairs, "somewhere-else"));
        Assert.Null(VirtualCable.Choose(pairs, "R1"));
    }

    [Fact]
    public void OnlyTheCableMicrophoneSideIsHiddenFromTheMicrophoneList()
    {
        Assert.True(VirtualCable.IsCableMicrophone("CABLE Output (VB-Audio Virtual Cable)"));
        Assert.True(VirtualCable.IsCableMicrophone("CABLE-A Output (VB-Audio Cable A)"));
        Assert.False(VirtualCable.IsCableMicrophone("CABLE Input (VB-Audio Virtual Cable)"));
        Assert.False(VirtualCable.IsCableMicrophone("Microphone Array (Realtek(R) Audio)"));
        Assert.False(VirtualCable.IsCableMicrophone(null));
    }

    [Fact]
    public void AnErrorWinsOverEverythingElse()
    {
        Assert.Equal("The microphone was unplugged.", BridgeText.Describe(true, false, true, true, true, "Mic", "Studio", "CABLE Output", "The microphone was unplugged."));
    }

    [Fact]
    public void WithoutACableTheTextSaysWhatToInstall()
    {
        var text = BridgeText.Describe(false, false, true, true, false, null, null, null, null);

        Assert.Contains("VB-CABLE", text);
        Assert.Contains("restart Windows", text);
    }

    [Fact]
    public void ABusyCableExplainsTheClash()
    {
        var text = BridgeText.Describe(true, true, true, true, false, null, null, null, null);

        Assert.Contains("Full control", text);
        Assert.Contains("second cable", text);
    }

    [Fact]
    public void TheStatesGoFromOffToWaitingToRunning()
    {
        Assert.StartsWith("Off.", BridgeText.Describe(true, false, false, false, false, null, null, null, null));
        Assert.StartsWith("Waiting.", BridgeText.Describe(true, false, true, false, false, null, null, null, null));
        Assert.StartsWith("Starting.", BridgeText.Describe(true, false, true, true, false, null, null, null, null));

        var running = BridgeText.Describe(true, false, true, true, true, "Microphone Array (Realtek(R) Audio)", "Studio", "CABLE Output (VB-Audio Virtual Cable)", null);
        Assert.StartsWith("Running.", running);
        Assert.Contains("Microphone Array (Realtek(R) Audio) is cleaned with Studio", running);
        Assert.Contains("\"CABLE Output (VB-Audio Virtual Cable)\"", running);
    }

    [Fact]
    public void TheBridgeSettingIsOffByDefaultAndSurvivesSaving()
    {
        var file = Path.Combine(Path.GetTempPath(), "audora-test-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var defaults = new AppSettings();
            Assert.False(defaults.MicrophoneBridge);
            Assert.Null(defaults.BridgeMicrophoneId);

            var store = new SettingsStore(file);
            store.Save(store.Serialize(new AppSettings { MicrophoneBridge = true, BridgeMicrophoneId = "mic-1" }));
            var loaded = store.Load();

            Assert.True(loaded.MicrophoneBridge);
            Assert.Equal("mic-1", loaded.BridgeMicrophoneId);
        }
        finally
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }
}
