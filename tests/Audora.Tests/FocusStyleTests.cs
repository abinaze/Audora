using System.Xml.Linq;

namespace Audora.Tests;

/// <summary>
/// Keeps focus tidy: no dotted Windows focus box on any control, and no blue border drawn around a control after a click.
/// The checks read the style files.
/// </summary>
public class FocusStyleTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string AppFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Audora.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Audora.App");
    }

    private static string[] StyleFiles() =>
        new[] { "Buttons", "Inputs", "Surfaces" }.Select(name => Path.Combine(AppFolder(), "Themes", name + ".xaml")).ToArray();

    [Fact]
    public void ControlStylesHideTheDottedFocusBox()
    {
        var focusable = new HashSet<string> { "Button", "ToggleButton", "RadioButton", "Slider", "TextBox", "Expander" };
        var missing = StyleFiles()
            .SelectMany(path => XDocument.Load(path).Descendants())
            .Where(e => e.Name.LocalName == "Style" && e.Attribute(Xaml + "Key") is not null)
            .Where(style => focusable.Contains((string?)style.Attribute("TargetType") ?? string.Empty))
            .Where(style => !style.Elements().Any(e => e.Name.LocalName == "Setter" && (string?)e.Attribute("Property") == "FocusVisualStyle"))
            .Select(style => (string)style.Attribute(Xaml + "Key")!)
            .ToList();

        Assert.True(missing.Count == 0, "Styles that still show the dotted focus box: " + string.Join(", ", missing));
    }

    [Fact]
    public void ClickingAControlNeverDrawsABlueBorder()
    {
        var found = StyleFiles()
            .Where(path => File.ReadAllText(path).Contains("FocusRingBrush", StringComparison.Ordinal)
                           || File.ReadAllText(path).Contains("x:Name=\"Ring\"", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(found.Count == 0, "Focus borders are drawn in: " + string.Join(", ", found));
    }

    [Fact]
    public void PageTitlesUseTheTitleStyleInsteadOfASize()
    {
        var files = new[] { Path.Combine(AppFolder(), "MainWindow.xaml") }
            .Concat(Directory.GetFiles(Path.Combine(AppFolder(), "Views"), "*.xaml"));
        var found = files.Where(f => File.ReadAllText(f).Contains("FontSize=\"28\"", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(found.Count == 0, "Titles set by hand instead of TitleText: " + string.Join(", ", found));
    }
}
