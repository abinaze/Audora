using Audora.Core.Audio;

namespace Audora.Tests;

public class MicrophoneLevelTextTests
{
    [Fact]
    public void ASilentMicrophoneThatWindowsHasMutedSaysSo()
    {
        var text = MicrophoneLevelText.Describe(MicrophoneVerdict.Silent, true);

        Assert.Equal(MicrophoneLevelText.MutedInWindows, text);
        Assert.Contains("muted", text);
        Assert.Contains("Health", text);
    }

    [Fact]
    public void ASilentMicrophoneThatIsNotMutedKeepsTheUsualWords()
    {
        Assert.Equal(MicrophoneCheck.Describe(MicrophoneVerdict.Silent), MicrophoneLevelText.Describe(MicrophoneVerdict.Silent, false));
        Assert.Equal(MicrophoneCheck.Describe(MicrophoneVerdict.Silent), MicrophoneLevelText.Describe(MicrophoneVerdict.Silent, null));
    }

    [Fact]
    public void TheMuteOnlyMattersWhenNothingArrived()
    {
        Assert.Equal(MicrophoneCheck.Describe(MicrophoneVerdict.Good), MicrophoneLevelText.Describe(MicrophoneVerdict.Good, true));
        Assert.Equal(MicrophoneCheck.Describe(MicrophoneVerdict.VeryQuiet), MicrophoneLevelText.Describe(MicrophoneVerdict.VeryQuiet, true));
    }
}
