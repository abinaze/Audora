using System.Text.Json;
using Audora.Core.Cleanup;

namespace Audora.Core.Settings;

/// <summary>Loads and saves <see cref="AppSettings"/>. A damaged file never stops Audora from starting.</summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>How many times a busy file is tried before giving up, and how long to wait between tries.</summary>
    private const int LoadAttempts = 3;
    private const int RetryWaitMs = 150;

    private readonly object _gate = new();
    private readonly string _path;

    public SettingsStore(string path) => _path = path;

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Audora", "settings.json");

    public AppSettings Load()
    {
        for (var attempt = 1; attempt <= LoadAttempts; attempt++)
        {
            try
            {
                if (!File.Exists(_path))
                {
                    return new AppSettings();
                }

                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path), Options);
                return Normalize(loaded ?? new AppSettings());
            }
            catch (IOException) when (attempt < LoadAttempts)
            {
                // A backup tool or a virus scanner can hold the file for a moment. A good file is never set aside for that.
                Thread.Sleep(RetryWaitMs);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Still busy or not allowed: use the defaults for this run and leave the file where it is.
                return new AppSettings();
            }
            catch (Exception)
            {
                // The text is not valid settings. Keep the file for inspection and start fresh.
                try { File.Move(_path, _path + ".bad", true); } catch { }
                return new AppSettings();
            }
        }

        return new AppSettings();
    }

    public string Serialize(AppSettings settings) => JsonSerializer.Serialize(settings, Options);

    /// <summary>Writes to a temporary file first, so a crash can never leave a half-written settings file.</summary>
    public void Save(string json)
    {
        lock (_gate)
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var temp = _path + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, _path, true);
        }
    }

    private static AppSettings Normalize(AppSettings s)
    {
        s.Devices ??= new();
        s.Presets ??= new();
        s.Groups ??= new();
        s.Microphones ??= new();

        // A hand-edited or damaged file can hold empty entries. They are dropped instead of stopping Audora.
        s.Devices.RemoveAll(item => item is null);
        s.Presets.RemoveAll(item => item is null);
        s.Groups.RemoveAll(item => item is null);
        s.Microphones.RemoveAll(item => item is null);

        foreach (var microphone in s.Microphones)
        {
            microphone.Id ??= string.Empty;
            microphone.Name ??= string.Empty;
            microphone.NoiseStrength = double.IsFinite(microphone.NoiseStrength)
                ? Math.Clamp(microphone.NoiseStrength, 0, 100)
                : 100;
            microphone.NoiseEngine = NoiseEngines.Normalize(microphone.NoiseEngine);
        }

        s.SharedSound = Fix(s.SharedSound);

        foreach (var device in s.Devices)
        {
            device.Id ??= string.Empty;
            device.Name ??= string.Empty;
            device.Type ??= "Unknown";
            device.Volume = Limit(device.Volume, 0, 200, 100);
            device.Balance = Limit(device.Balance, -100, 100, 0);
            device.Delay = Limit(device.Delay, 0, 2000, 0);
            device.NoiseStrength = Limit(device.NoiseStrength, 0, 100, 100);
            device.NoiseEngine = NoiseModes.EngineForOutput(device.NoiseEngine);
            if (device.OwnSound is not null)
            {
                device.OwnSound = Fix(device.OwnSound);
            }
        }

        foreach (var preset in s.Presets)
        {
            preset.Name ??= string.Empty;
            preset.Sound = Fix(preset.Sound);
        }

        foreach (var group in s.Groups)
        {
            group.Id = string.IsNullOrWhiteSpace(group.Id) ? Guid.NewGuid().ToString("N") : group.Id;
            group.Name = string.IsNullOrWhiteSpace(group.Name) ? "Group" : group.Name;
            group.Volume = Limit(group.Volume, 0, 200, 100);
            group.Members ??= new();
            group.Members.RemoveAll(member => member is null);
            foreach (var member in group.Members)
            {
                member.DeviceId ??= string.Empty;
                member.Name ??= string.Empty;
            }
        }

        return s;
    }

    /// <summary>Keeps a saved number inside the range the controls allow. Anything that is not a number gets the fallback.</summary>
    private static double Limit(double value, double min, double max, double fallback) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

    private static SavedSound Fix(SavedSound? sound)
    {
        sound ??= new SavedSound();
        sound.Preset = string.IsNullOrWhiteSpace(sound.Preset) ? "Original" : sound.Preset;

        var bands = new double[10];
        if (sound.Bands is not null)
        {
            Array.Copy(sound.Bands, bands, Math.Min(sound.Bands.Length, 10));
        }

        sound.Bands = bands;
        return sound;
    }
}
