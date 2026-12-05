using Audora.Core.Settings;

namespace Audora.Tests;

public class BridgeSettingsTests
{
    [Fact]
    public void TheBridgeTakesTheDefaultMicrophoneUnlessTurnedOff()
    {
        Assert.True(new AppSettings().BridgeSetsDefault);
    }

    [Fact]
    public void TheChoiceToLeaveTheDefaultMicrophoneAloneSurvivesSaving()
    {
        var file = Path.Combine(Path.GetTempPath(), "audora-test-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var store = new SettingsStore(file);
            store.Save(store.Serialize(new AppSettings { MicrophoneBridge = true, BridgeSetsDefault = false }));

            var loaded = store.Load();

            Assert.True(loaded.MicrophoneBridge);
            Assert.False(loaded.BridgeSetsDefault);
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
