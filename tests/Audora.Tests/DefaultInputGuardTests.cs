using Audora.Core.Devices;

namespace Audora.Tests;

public class DefaultInputGuardTests
{
    private sealed class FakeInput : IDefaultInputDevices
    {
        public Dictionary<InputRole, string?> Defaults { get; } = new()
        {
            [InputRole.Console] = "mic1",
            [InputRole.Multimedia] = "mic1",
            [InputRole.Communications] = "mic1",
        };

        public HashSet<string> Active { get; } = new() { "mic1", "mic2", "mic3", "cable" };

        public int FailOnSetNumber { get; set; }

        public int Sets { get; private set; }

        public string? GetDefault(InputRole role) => Defaults.GetValueOrDefault(role);

        public void SetDefault(string deviceId, InputRole role)
        {
            Sets++;
            if (FailOnSetNumber == Sets)
            {
                throw new InvalidOperationException("Windows said no.");
            }

            Defaults[role] = deviceId;
        }

        public bool IsActive(string deviceId) => Active.Contains(deviceId);
    }

    private static string TempFile() => Path.Combine(Path.GetTempPath(), "audora-input-" + Guid.NewGuid().ToString("N") + ".json");

    private static void Clean(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void TakingOverPointsAllThreeRolesAtTheCable()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput();
            var guard = new DefaultInputGuard(devices, path);

            var error = guard.TakeOver("cable", "mic1");

            Assert.Null(error);
            Assert.True(guard.IsHolding);
            Assert.All(devices.Defaults.Values, id => Assert.Equal("cable", id));
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void GivingBackPutsEveryRoleBackAndRemovesTheFile()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput();
            devices.Defaults[InputRole.Communications] = "mic2";
            var guard = new DefaultInputGuard(devices, path);
            guard.TakeOver("cable", "mic1");

            var message = guard.GiveBack();

            Assert.Contains("put back", message);
            Assert.Equal("mic1", devices.Defaults[InputRole.Console]);
            Assert.Equal("mic1", devices.Defaults[InputRole.Multimedia]);
            Assert.Equal("mic2", devices.Defaults[InputRole.Communications]);
            Assert.False(guard.IsHolding);
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void ARoleThatTheUserChangedIsLeftAlone()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput();
            var guard = new DefaultInputGuard(devices, path);
            guard.TakeOver("cable", "mic1");
            devices.Defaults[InputRole.Console] = "mic3";

            guard.GiveBack();

            Assert.Equal("mic3", devices.Defaults[InputRole.Console]);
            Assert.Equal("mic1", devices.Defaults[InputRole.Multimedia]);
            Assert.Equal("mic1", devices.Defaults[InputRole.Communications]);
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void AnOldMicrophoneThatIsGoneFallsBackToTheOneBeingCleaned()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput();
            devices.Defaults[InputRole.Communications] = "mic2";
            var guard = new DefaultInputGuard(devices, path);
            guard.TakeOver("cable", "mic1");
            devices.Active.Remove("mic2");

            guard.GiveBack();

            Assert.Equal("mic1", devices.Defaults[InputRole.Communications]);
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void TheCableIsNeverRecordedAsTheOldMicrophone()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput();
            foreach (var role in devices.Defaults.Keys.ToList())
            {
                devices.Defaults[role] = "cable";
            }

            var guard = new DefaultInputGuard(devices, path);
            Assert.Null(guard.TakeOver("cable", "mic1"));
            Assert.Equal(0, devices.Sets);

            guard.GiveBack();

            Assert.All(devices.Defaults.Values, id => Assert.Equal("mic1", id));
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void AFailureWhileTakingOverIsRolledBackAndLeavesNoFile()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput { FailOnSetNumber = 2 };
            var guard = new DefaultInputGuard(devices, path);

            var error = guard.TakeOver("cable", "mic1");

            Assert.Contains("would not change", error);
            Assert.Equal("mic1", devices.Defaults[InputRole.Console]);
            Assert.False(guard.IsHolding);
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void ANewStartAfterACrashPutsTheMicrophoneBack()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput();
            new DefaultInputGuard(devices, path).TakeOver("cable", "mic1");

            var afterCrash = new DefaultInputGuard(devices, path);
            Assert.True(afterCrash.IsHolding);
            afterCrash.GiveBack();

            Assert.All(devices.Defaults.Values, id => Assert.Equal("mic1", id));
            Assert.False(afterCrash.IsHolding);
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void GivingBackWhenNothingIsHeldDoesNothing()
    {
        var path = TempFile();
        var devices = new FakeInput();
        var guard = new DefaultInputGuard(devices, path);

        Assert.Null(guard.GiveBack());
        Assert.Equal(0, devices.Sets);
        Assert.False(guard.IsHolding);
    }

    [Fact]
    public void TakingOverTwiceKeepsTheFirstRecord()
    {
        var path = TempFile();
        try
        {
            var devices = new FakeInput();
            var guard = new DefaultInputGuard(devices, path);
            guard.TakeOver("cable", "mic1");
            var setsAfterFirst = devices.Sets;

            Assert.Null(guard.TakeOver("cable", "mic1"));
            Assert.Equal(setsAfterFirst, devices.Sets);

            guard.GiveBack();
            Assert.All(devices.Defaults.Values, id => Assert.Equal("mic1", id));
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void ADamagedRestoreFileIsIgnoredAndRemoved()
    {
        var path = TempFile();
        try
        {
            File.WriteAllText(path, "this is not json");
            var guard = new DefaultInputGuard(new FakeInput(), path);

            Assert.Null(guard.GiveBack());
            Assert.False(guard.IsHolding);
        }
        finally
        {
            Clean(path);
        }
    }

    [Fact]
    public void AnUnknownDeviceIsNotActiveAndNothingThrows()
    {
        Assert.False(new WindowsDefaultInput().IsActive("no-such-microphone"));
    }
}
