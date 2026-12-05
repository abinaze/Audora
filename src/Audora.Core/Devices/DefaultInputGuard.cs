using System.Text.Json;

namespace Audora.Core.Devices;

/// <summary>The three Windows roles of a default device.</summary>
public enum InputRole
{
    Console = 0,
    Multimedia = 1,
    Communications = 2,
}

/// <summary>What the guard needs from Windows. A fake stands in for it in the tests.</summary>
public interface IDefaultInputDevices
{
    string? GetDefault(InputRole role);

    void SetDefault(string deviceId, InputRole role);

    bool IsActive(string deviceId);
}

/// <summary>What the Windows default microphones were before Audora took them over.</summary>
public sealed class InputRestorePoint
{
    public string CableId { get; set; } = string.Empty;

    public string? ConsoleId { get; set; }

    public string? MultimediaId { get; set; }

    public string? CommunicationsId { get; set; }

    /// <summary>The microphone that is being cleaned. Used when an earlier default is no longer connected.</summary>
    public string? FallbackId { get; set; }

    public DateTime TakenUtc { get; set; }

    public string? For(InputRole role) => role switch
    {
        InputRole.Console => ConsoleId,
        InputRole.Multimedia => MultimediaId,
        _ => CommunicationsId,
    };
}

/// <summary>
/// Makes a virtual cable's microphone the Windows default microphone and puts the old defaults back. The old defaults
/// are written to a small file before anything changes, so a crash or a forced close can be undone the next time Audora
/// starts. A role that someone else changed in the meantime is never touched.
/// </summary>
public sealed class DefaultInputGuard
{
    private static readonly InputRole[] Roles = { InputRole.Console, InputRole.Multimedia, InputRole.Communications };

    private readonly IDefaultInputDevices _devices;
    private readonly string _path;

    public DefaultInputGuard(IDefaultInputDevices devices, string? path = null)
    {
        _devices = devices ?? throw new ArgumentNullException(nameof(devices));
        _path = string.IsNullOrWhiteSpace(path) ? DefaultPath : path;
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Audora", "input-restore.json");

    /// <summary>True while Audora has taken over the default microphone and has not given it back.</summary>
    public bool IsHolding => File.Exists(_path);

    /// <summary>Takes over the default microphone. Returns null on success or when it already holds it, or a plain sentence.</summary>
    public string? TakeOver(string cableId, string? fallbackId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cableId);

        var existing = Load();
        if (existing is not null)
        {
            if (Same(existing.CableId, cableId))
            {
                return null;
            }

            GiveBack();
        }

        var point = new InputRestorePoint { CableId = cableId, FallbackId = fallbackId, TakenUtc = DateTime.UtcNow };
        foreach (var role in Roles)
        {
            var current = SafeGet(role);
            Assign(point, role, Same(current, cableId) ? fallbackId : current);
        }

        // Written first, so that a crash can be undone.
        Save(point);

        var changed = new List<InputRole>();
        try
        {
            foreach (var role in Roles)
            {
                if (Same(SafeGet(role), cableId))
                {
                    continue;
                }

                _devices.SetDefault(cableId, role);
                changed.Add(role);
            }
        }
        catch (Exception)
        {
            foreach (var role in changed)
            {
                try
                {
                    var previous = point.For(role);
                    if (previous is not null && _devices.IsActive(previous))
                    {
                        _devices.SetDefault(previous, role);
                    }
                }
                catch (Exception)
                {
                    // Nothing more can be done for this role.
                }
            }

            Delete();
            return "Windows would not change the default microphone. Choose the cable's microphone in Windows Sound settings, or switch this off.";
        }

        return null;
    }

    /// <summary>Puts the old default microphones back. Returns null when nothing was held, or a plain sentence.</summary>
    public string? GiveBack()
    {
        var point = Load();
        if (point is null)
        {
            return null;
        }

        var restored = 0;
        var failed = false;
        foreach (var role in Roles)
        {
            // Not the cable any more: the person chose something else, so it stays as they set it.
            if (!Same(SafeGet(role), point.CableId))
            {
                continue;
            }

            var target = Pick(point.For(role), point.FallbackId);
            if (target is null)
            {
                continue;
            }

            try
            {
                _devices.SetDefault(target, role);
                restored++;
            }
            catch (Exception)
            {
                failed = true;
            }
        }

        if (failed)
        {
            return "Windows would not put the default microphone back. Choose it in Windows Sound settings. Audora tries again the next time it starts.";
        }

        Delete();
        return restored > 0
            ? "The Windows default microphone was put back."
            : "The Windows default microphone was left as it is, because it is no longer the cable.";
    }

    private string? Pick(string? previous, string? fallback)
    {
        if (previous is not null && _devices.IsActive(previous))
        {
            return previous;
        }

        return fallback is not null && _devices.IsActive(fallback) ? fallback : null;
    }

    private string? SafeGet(InputRole role)
    {
        try
        {
            return _devices.GetDefault(role);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool Same(string? a, string? b) =>
        a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static void Assign(InputRestorePoint point, InputRole role, string? id)
    {
        switch (role)
        {
            case InputRole.Console:
                point.ConsoleId = id;
                break;
            case InputRole.Multimedia:
                point.MultimediaId = id;
                break;
            default:
                point.CommunicationsId = id;
                break;
        }
    }

    private InputRestorePoint? Load()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        try
        {
            var point = JsonSerializer.Deserialize<InputRestorePoint>(File.ReadAllText(_path));
            if (point is not null && !string.IsNullOrWhiteSpace(point.CableId))
            {
                return point;
            }
        }
        catch (Exception)
        {
            // A damaged file is removed below.
        }

        Delete();
        return null;
    }

    private void Save(InputRestorePoint point)
    {
        var folder = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(point, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporary, _path, overwrite: true);
    }

    private void Delete()
    {
        try
        {
            File.Delete(_path);
        }
        catch (Exception)
        {
            // The file is small and harmless. The next start looks at it again.
        }
    }
}
