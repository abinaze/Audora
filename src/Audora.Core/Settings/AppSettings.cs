namespace Audora.Core.Settings;

/// <summary>Everything Audora remembers between runs. Stored as a small JSON file on this computer.</summary>
public sealed class AppSettings
{
    public int Version { get; set; } = 1;

    public bool DarkTheme { get; set; } = true;

    public List<SavedDevice> Devices { get; set; } = new();

    /// <summary>The sound used by "All devices".</summary>
    public SavedSound SharedSound { get; set; } = new();

    /// <summary>Presets the user saved.</summary>
    public List<SavedPreset> Presets { get; set; } = new();

    public List<SavedGroup> Groups { get; set; } = new();

    /// <summary>What Audora remembers about each microphone.</summary>
    public List<SavedMicrophone> Microphones { get; set; } = new();

    public string? ActiveGroupId { get; set; }

    /// <summary>Closing the window keeps Audora running in the tray.</summary>
    public bool CloseToTray { get; set; } = true;

    /// <summary>Minimizing hides the window from the taskbar.</summary>
    public bool MinimizeToTray { get; set; }

    /// <summary>The "still running in the tray" note has been shown once.</summary>
    public bool TrayHintShown { get; set; }

    /// <summary>Turn the Audora engine on by itself when the app starts. Off by default, so nothing starts touching audio on its own.</summary>
    public bool StartEngineOn { get; set; }

    /// <summary>Send the cleaned microphone to other apps through a virtual cable while Audora is on.</summary>
    public bool MicrophoneBridge { get; set; }

    /// <summary>The microphone that the bridge listens to. Null until the person picks one.</summary>
    public string? BridgeMicrophoneId { get; set; }

    /// <summary>While the bridge runs, make the cable's microphone the Windows default microphone and put the old one back after. Only used when the bridge itself is switched on.</summary>
    public bool BridgeSetsDefault { get; set; } = true;

    /// <summary>How Windows audio looked the last time Audora was turned on, so it can be put back.</summary>
    public SavedRestorePoint? RestorePoint { get; set; }
}

public sealed class SavedSound
{
    public string Preset { get; set; } = "Original";

    public double[] Bands { get; set; } = new double[10];

    public double Preamp { get; set; }

    public double Bass { get; set; }

    public double Treble { get; set; }

    public double Width { get; set; } = 100;

    public double Virtualizer { get; set; }

    public double ReverbAmount { get; set; }

    public string ReverbRoom { get; set; } = "Room";

    public double VoiceClarity { get; set; }

    public double Stabilizer { get; set; }
}

public sealed class SavedDevice
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>The connection type name, for example Bluetooth or Usb.</summary>
    public string Type { get; set; } = "Unknown";

    public DateTime LastSeenUtc { get; set; }

    /// <summary>Was playing when Audora last ran.</summary>
    public bool Selected { get; set; }

    public double Volume { get; set; } = 100;

    public bool Muted { get; set; }

    public double Balance { get; set; }

    public double Delay { get; set; }

    /// <summary>Noise removal was on for this device.</summary>
    public bool NoiseRemoval { get; set; }

    /// <summary>How much of the sound is the cleaned one, 0 to 100.</summary>
    public double NoiseStrength { get; set; } = 100;

    /// <summary>Noise removal works only while a call app is in front, so music is never touched. On unless switched off.</summary>
    public bool NoiseOnlyInCalls { get; set; } = true;

    /// <summary>"Standard" (RNNoise) or "Studio" (DeepFilterNet3) for the sound this device plays.</summary>
    public string NoiseEngine { get; set; } = "Standard";

    /// <summary>Set when this device has its own sound instead of the shared one.</summary>
    public SavedSound? OwnSound { get; set; }
}

public sealed class SavedPreset
{
    public string Name { get; set; } = string.Empty;

    public SavedSound Sound { get; set; } = new();
}

public sealed class SavedGroup
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = "Group";

    public double Volume { get; set; } = 100;

    public bool Muted { get; set; }

    public List<SavedMember> Members { get; set; } = new();
}

public sealed class SavedMember
{
    public string DeviceId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
}
