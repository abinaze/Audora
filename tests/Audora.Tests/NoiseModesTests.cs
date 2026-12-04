using Audora.Core.Audio;
using Audora.Core.Cleanup;
using Audora.Core.Settings;

namespace Audora.Tests;

public class NoiseModesTests
{
    [Fact]
    public void TheTwoFlagsBecomeOneChoice()
    {
        Assert.Equal(NoiseMode.Off, NoiseModes.From(false, true));
        Assert.Equal(NoiseMode.Off, NoiseModes.From(false, false));
        Assert.Equal(NoiseMode.DuringCalls, NoiseModes.From(true, true));
        Assert.Equal(NoiseMode.Always, NoiseModes.From(true, false));
    }

    [Fact]
    public void TheChoiceBecomesTheFlagsAgain()
    {
        Assert.False(NoiseModes.IsOn(NoiseMode.Off));
        Assert.True(NoiseModes.IsOn(NoiseMode.DuringCalls));
        Assert.True(NoiseModes.IsOn(NoiseMode.Always));
        Assert.True(NoiseModes.OnlyInCalls(NoiseMode.DuringCalls, false));
        Assert.False(NoiseModes.OnlyInCalls(NoiseMode.Always, true));
        Assert.True(NoiseModes.OnlyInCalls(NoiseMode.Off, true));
        Assert.False(NoiseModes.OnlyInCalls(NoiseMode.Off, false));
    }

    [Fact]
    public void EveryChoiceHasPlainWords()
    {
        Assert.Equal("Off", NoiseModes.Label(NoiseMode.Off));
        Assert.Equal("During calls", NoiseModes.Label(NoiseMode.DuringCalls));
        Assert.Equal("Always", NoiseModes.Label(NoiseMode.Always));
        Assert.Contains("call app", NoiseModes.Hint(NoiseMode.DuringCalls));
        Assert.Contains("music included", NoiseModes.Hint(NoiseMode.Always));
    }

    [Fact]
    public void APlaybackDeviceUsesStandardUnlessStudioWasChosen()
    {
        Assert.Equal("Standard", NoiseModes.EngineForOutput(null));
        Assert.Equal("Standard", NoiseModes.EngineForOutput(string.Empty));
        Assert.Equal("Standard", NoiseModes.EngineForOutput("nonsense"));
        Assert.Equal("Studio", NoiseModes.EngineForOutput("studio"));
        Assert.Equal("Studio", NoiseModes.EngineForOutput(" STUDIO "));
        Assert.Equal("Standard", new DeviceSettings().NoiseEngine);
    }

    [Fact]
    public void TheEngineWordsWarnAboutTheCostOfStudio()
    {
        Assert.Contains("40 ms", NoiseModes.EngineHint("Studio"));
        Assert.Contains("processor core", NoiseModes.EngineHint("Studio"));
        Assert.Contains("20 ms", NoiseModes.EngineHint("Standard"));
    }

    [Fact]
    public void ASavedDeviceKeepsItsEngineAndOldFilesGetStandard()
    {
        var file = Path.Combine(Path.GetTempPath(), "audora-test-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var store = new SettingsStore(file);
            store.Save("{\"Devices\":["
                + "{\"Id\":\"a\",\"Name\":\"Old file\"},"
                + "{\"Id\":\"b\",\"Name\":\"Studio\",\"NoiseEngine\":\"studio\"},"
                + "{\"Id\":\"c\",\"Name\":\"Broken\",\"NoiseEngine\":\"nonsense\"},"
                + "{\"Id\":\"d\",\"Name\":\"Empty\",\"NoiseEngine\":null}]}");

            var devices = store.Load().Devices;

            Assert.Equal("Standard", devices.Single(d => d.Id == "a").NoiseEngine);
            Assert.Equal("Studio", devices.Single(d => d.Id == "b").NoiseEngine);
            Assert.Equal("Standard", devices.Single(d => d.Id == "c").NoiseEngine);
            Assert.Equal("Standard", devices.Single(d => d.Id == "d").NoiseEngine);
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
