namespace Audora.Tests;

/// <summary>
/// The installer and the app have to agree on a few names, and the installer has to keep a few promises.
/// The installer cannot be run in the tests, so these read its script.
/// </summary>
public class InstallerContractTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Audora.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string Installer() => File.ReadAllText(Path.Combine(Root(), "installer", "Audora.iss"));

    private static string AppStart() => File.ReadAllText(Path.Combine(Root(), "src", "Audora.App", "App.xaml.cs"));

    [Theory]
    [InlineData("Local\\Audora.Quit")]
    [InlineData("Local\\Audora.SingleInstance")]
    public void TheInstallerAndTheAppUseTheSameNames(string name)
    {
        Assert.Contains(name, Installer());
        Assert.Contains(name, AppStart());
    }

    [Fact]
    public void TheInstallerAsksAudoraToQuitBeforeEndingIt()
    {
        var script = Installer();
        var ask = script.IndexOf("Audora.Quit", StringComparison.Ordinal);
        var force = script.IndexOf("taskkill", StringComparison.Ordinal);

        Assert.True(ask >= 0, "The installer never asks Audora to quit.");
        Assert.True(force > ask, "The installer ends Audora by force before it asks it to quit.");
    }

    [Fact]
    public void UninstallKeepsYourSettingsUnlessYouAgree()
    {
        Assert.Contains("MB_YESNO or MB_DEFBUTTON2", Installer());
    }

    [Fact]
    public void TheInstallerShowsVersionDetailsAndNeedsWindows10OrNewer()
    {
        var script = Installer();

        Assert.Contains("MinVersion=10.0.17763", script);
        Assert.Contains("VersionInfoVersion=", script);
        Assert.Contains("VersionInfoDescription=", script);
    }
}
