namespace Audora.App.ViewModels;

public sealed partial class MainViewModel
{
    private MicrophoneViewModel? _microphone;

    /// <summary>Sends the cleaned microphone to other apps through a virtual cable while Audora is on.</summary>
    public MicrophoneBridgeViewModel Bridge { get; private set; } = null!;

    /// <summary>The Microphone page. Created the first time it is shown. Nothing listens until you press Test.</summary>
    public MicrophoneViewModel Microphone =>
        _microphone ??= new MicrophoneViewModel(_devices, _ui, _settings.Microphones, Bridge);

    public bool IsMicrophoneTab
    {
        get => _tab == 5;
        set
        {
            if (value)
            {
                Microphone.Refresh();
            }
            else
            {
                _microphone?.StopTest();
            }

            SelectTab(5, value);
        }
    }
}
