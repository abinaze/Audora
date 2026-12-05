using Audora.Core.Devices;

namespace Audora.Tests;

public class DefaultInputWatchdogTests
{
    private sealed class FakeInput : IDefaultInputDevices
    {
        public Dictionary<InputRole, string?> Defaults { get; } = new()
        {
            [InputRole.Console] = "mic1",
            [InputRole.Multimedia] = "mic1",
            [InputRole.Communications] = "mic1",
        };

        public string? GetDefault(InputRole role) => Defaults.GetValueOrDefault(role);

        public void SetDefault(string deviceId, InputRole role) => Defaults[role] = deviceId;

        public bool IsActive(string deviceId) => deviceId is "mic1" or "cable";
    }

    private static string TempFile() => Path.Combine(Path.GetTempPath(), "audora-watch-" + Guid.NewGuid().ToString("N") + ".json");

    private static void Clean(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void WhenAudoraVanishesTheMicrophoneIsPutBackAtOnce()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput();
            var guard = new DefaultInputGuard(devices, path);
            guard.TakeOver("cable", "mic1");

            var message = DefaultInputWatchdog.Watch(guard, _ => true);

            Assert.Contains("put back", message);
            Assert.All(devices.Defaults.Values, id => Assert.Equal("mic1", id));
            Assert.False(guard.IsHolding);
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void WhenAudoraGivesTheMicrophoneBackItselfTheWatcherJustLeaves()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput();
            var guard = new DefaultInputGuard(devices, path);
            guard.TakeOver("cable", "mic1");
            var calls = 0;

            var message = DefaultInputWatchdog.Watch(guard, _ =>
            {
                calls++;
                guard.GiveBack();
                return false;
            });

            Assert.Null(message);
            Assert.Equal(1, calls);
            Assert.All(devices.Defaults.Values, id => Assert.Equal("mic1", id));
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void NothingHeldMeansNothingToWatch()
    {
        var path = TempFile();
        var guard = new DefaultInputGuard(new FakeInput(), path);
        var calls = 0;

        var message = DefaultInputWatchdog.Watch(guard, _ =>
        {
            calls++;
            return true;
        });

        Assert.Null(message);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void TheWatcherKeepsWaitingWhileAudoraRuns()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput();
            var guard = new DefaultInputGuard(devices, path);
            guard.TakeOver("cable", "mic1");
            var calls = 0;

            var message = DefaultInputWatchdog.Watch(guard, _ => ++calls == 4);

            Assert.Equal(4, calls);
            Assert.Contains("put back", message);
            Assert.All(devices.Defaults.Values, id => Assert.Equal("mic1", id));
        }
        finally
        {
            Clean(path);
        }
    }
}
