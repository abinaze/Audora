using Audora.Core.Settings;

namespace Audora.Tests;

/// <summary>Settings files written by an older Audora, by a newer one, or damaged by hand must never lose data or stop Audora starting.</summary>
public class SettingsMigrationTests
{
    private static string TempFile() =>
        Path.Combine(Path.GetTempPath(), "audora-test-" + Guid.NewGuid().ToString("N"), "settings.json");

    private static string Write(string json)
    {
        var file = TempFile();
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, json);
        return file;
    }

    private static void Cleanup(string file)
    {
        var dir = Path.GetDirectoryName(file)!;
        if (Directory.Exists(dir))
        {
            Directory.Delete(dir, true);
        }
    }

    private const string FirstRelease = """
        {
          "Version": 1,
          "DarkTheme": false,
          "Devices": [
            { "Id": "dev1", "Name": "Headphones (MT)", "Type": "Bluetooth", "LastSeenUtc": "2026-01-02T03:04:05Z",
              "Selected": true, "Volume": 125, "Muted": false, "Balance": 10, "Delay": 120, "OwnSound": null }
          ],
          "SharedSound": { "Preset": "Music", "Bands": [1,2,3,4,5,6,7,8,9,10], "Preamp": 0, "Bass": 2, "Treble": 1, "Width": 100 },
          "Presets": [ { "Name": "Night", "Sound": { "Preset": "Original", "Bands": [0,0,0,0,0,0,0,0,0,0] } } ],
          "Groups": [ { "Id": "g1", "Name": "Living room", "Volume": 90, "Muted": false,
                        "Members": [ { "DeviceId": "dev1", "Name": "Headphones (MT)" } ] } ],
          "ActiveGroupId": "g1",
          "CloseToTray": true,
          "MinimizeToTray": false
        }
        """;

    [Fact]
    public void FileFromTheFirstRelease_KeepsItsDataAndGetsSafeDefaultsForNewSettings()
    {
        var file = Write(FirstRelease);
        try
        {
            var settings = new SettingsStore(file).Load();

            Assert.False(File.Exists(file + ".bad"));
            Assert.False(settings.DarkTheme);
            Assert.Equal("g1", settings.ActiveGroupId);
            Assert.Single(settings.Devices);
            Assert.Equal(125, settings.Devices[0].Volume);
            Assert.Equal(120, settings.Devices[0].Delay);
            Assert.Equal("Music", settings.SharedSound.Preset);
            Assert.Equal(10, settings.SharedSound.Bands[9]);
            Assert.Equal("Night", settings.Presets[0].Name);
            Assert.Equal("Living room", settings.Groups[0].Name);
            Assert.Single(settings.Groups[0].Members);

            // Everything added after the first release starts in its safe state.
            Assert.Empty(settings.Microphones);
            Assert.False(settings.StartEngineOn);
            Assert.False(settings.MicrophoneBridge);
            Assert.True(settings.BridgeSetsDefault);
            Assert.False(settings.Devices[0].NoiseRemoval);
            Assert.Equal(100, settings.Devices[0].NoiseStrength);
            Assert.True(settings.Devices[0].NoiseOnlyInCalls);
            Assert.Equal("Standard", settings.Devices[0].NoiseEngine);
        }
        finally { Cleanup(file); }
    }

    [Fact]
    public void FileFromANewerAudora_IsStillRead()
    {
        var file = Write("""
            { "Version": 99, "DarkTheme": false, "SomethingNew": { "A": [1, 2, 3] },
              "Devices": [ { "Id": "a", "Name": "A", "Volume": 80, "ANewDeviceSetting": true } ] }
            """);
        try
        {
            var settings = new SettingsStore(file).Load();

            Assert.False(File.Exists(file + ".bad"));
            Assert.False(settings.DarkTheme);
            Assert.Equal(80, settings.Devices[0].Volume);
        }
        finally { Cleanup(file); }
    }

    [Fact]
    public void EmptyEntries_AreDroppedAndTheRestIsKept()
    {
        var file = Write("""
            { "Devices": [ null, { "Id": "a", "Name": "A" } ], "Presets": [ null ],
              "Groups": [ null, { "Id": "g", "Name": "G", "Members": [ null, { "DeviceId": "a", "Name": null } ] } ],
              "Microphones": [ null ] }
            """);
        try
        {
            var settings = new SettingsStore(file).Load();

            Assert.False(File.Exists(file + ".bad"));
            Assert.Single(settings.Devices);
            Assert.Equal("a", settings.Devices[0].Id);
            Assert.Empty(settings.Presets);
            Assert.Empty(settings.Microphones);
            Assert.Single(settings.Groups);
            Assert.Single(settings.Groups[0].Members);
            Assert.Equal(string.Empty, settings.Groups[0].Members[0].Name);
        }
        finally { Cleanup(file); }
    }

    [Fact]
    public void NumbersOutsideWhatTheControlsAllow_AreBroughtBack()
    {
        var file = Write("""
            { "Devices": [ { "Id": "a", "Name": "A", "Volume": 9999, "Balance": -500, "Delay": 99999.4, "NoiseStrength": 250 },
                           { "Id": "b", "Name": "B", "Volume": -20, "Balance": 500, "Delay": -5, "NoiseStrength": -1 } ],
              "Groups": [ { "Id": "g", "Name": "G", "Volume": -5 }, { "Id": "h", "Name": "H", "Volume": 1000 } ] }
            """);
        try
        {
            var settings = new SettingsStore(file).Load();

            Assert.Equal(200, settings.Devices[0].Volume);
            Assert.Equal(-100, settings.Devices[0].Balance);
            Assert.Equal(2000, settings.Devices[0].Delay);
            Assert.Equal(100, settings.Devices[0].NoiseStrength);
            Assert.Equal(0, settings.Devices[1].Volume);
            Assert.Equal(100, settings.Devices[1].Balance);
            Assert.Equal(0, settings.Devices[1].Delay);
            Assert.Equal(0, settings.Devices[1].NoiseStrength);
            Assert.Equal(0, settings.Groups[0].Volume);
            Assert.Equal(200, settings.Groups[1].Volume);
        }
        finally { Cleanup(file); }
    }

    [Fact]
    public void HalfWrittenFile_IsSetAsideAndDefaultsAreUsed()
    {
        var file = Write("{ \"Devices\": [ { \"Id\": \"a\", \"Na");
        try
        {
            var settings = new SettingsStore(file).Load();

            Assert.True(settings.DarkTheme);
            Assert.Empty(settings.Devices);
            Assert.False(File.Exists(file));
            Assert.True(File.Exists(file + ".bad"));
        }
        finally { Cleanup(file); }
    }

    [Fact]
    public void FileThatIsBusyForAMoment_IsReadOnceItIsFree()
    {
        var file = Write(FirstRelease);
        try
        {
            var hold = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None);
            var release = Task.Run(async () =>
            {
                await Task.Delay(60);
                hold.Dispose();
            });

            var settings = new SettingsStore(file).Load();
            release.Wait();

            Assert.Equal(125, settings.Devices[0].Volume);
            Assert.False(File.Exists(file + ".bad"));
        }
        finally { Cleanup(file); }
    }

    [Fact]
    public void FileThatStaysBusy_IsNeverSetAside()
    {
        var file = Write(FirstRelease);
        try
        {
            using var hold = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None);

            var settings = new SettingsStore(file).Load();

            Assert.Empty(settings.Devices);
            Assert.True(File.Exists(file));
            Assert.False(File.Exists(file + ".bad"));
        }
        finally { Cleanup(file); }
    }
}
