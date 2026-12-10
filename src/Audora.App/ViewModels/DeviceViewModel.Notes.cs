using Audora.Core.Devices;

namespace Audora.App.ViewModels;

public sealed partial class DeviceViewModel
{
    /// <summary>The silent virtual cable that Audora listens to in Full control mode.</summary>
    public bool IsVirtualInput => _name.Contains("CABLE Input", StringComparison.OrdinalIgnoreCase);

    /// <summary>The playback side of any virtual cable. Audora never plays sound on it.</summary>
    public bool IsVirtualCable => VirtualCable.IsCablePlayback(_name);

    /// <summary>The virtual cable is not the default yet, so Full control can be turned on from its card.</summary>
    public bool ShowTurnOnFullControl => IsVirtualInput && !_isDefault;

    /// <summary>The virtual cable is the default, which is Full control, so it can be turned off from its card.</summary>
    public bool ShowTurnOffFullControl => IsVirtualInput && _isDefault;

    public string DefaultNote => IsVirtualCable && !_isDefault
        ? "This is a virtual cable. Audora uses it for Full control and the cleaned microphone, so it does not play sound."
        : IsVirtualInput
            ? "This is the virtual cable Audora listens to. It makes no sound itself, so each other device has full control."
            : "This is the Windows default. It plays directly, with the master volume. Turn on Full control in Settings to shape its sound.";
}
