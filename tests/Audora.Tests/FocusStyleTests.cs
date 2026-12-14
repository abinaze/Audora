using System.Xml.Linq;

namespace Audora.Tests;

/// <summary>
/// Keeps keyboard focus tidy: no dotted Windows focus box on any control, and focus rings that sit inside the control
/// so a page edge can never cut them off. The checks read the style files.
/// </summary>
public class FocusStyleTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string ThemesFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Audora.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Audora.App", "Themes");
    }

    private static IEnumerable<XElement> Styles() =>
        new[] { "Buttons", "Inputs", "Surfaces" }
            .SelectMany(name => XDocument.Load(Path.Combine(ThemesFolder(), name + ".xaml")).Descendants())
            .Where(e => e.Name.LocalName == "Style" && e.Attribute(Xaml + "Key") is not null);

    [Fact]
    public void ControlStylesHideTheDottedFocusBox()
    {
        var focusable = new HashSet<string> { "Button", "ToggleButton", "RadioButton", "Slider", "TextBox", "Expander" };
        var missing = Styles()
            .Where(style => focusable.Contains((string?)style.Attribute("TargetType") ?? string.Empty))
            .Where(style => !style.Elements().Any(e => e.Name.LocalName == "Setter" && (string?)e.Attribute("Property") == "FocusVisualStyle"))
            .Select(style => (string)style.Attribute(Xaml + "Key")!)
            .ToList();

        Assert.True(missing.Count == 0, "Styles that still show the dotted focus box: " + string.Join(", ", missing));
    }

    [Fact]
    public void FocusRingsSitInsideTheirControlExceptOnSliders()
    {
        var outside = new List<string>();
        foreach (var style in Styles())
        {
            var key = (string)style.Attribute(Xaml + "Key")!;
            if (key is "AudoraSlider" or "VerticalSlider")
            {
                continue;
            }

            foreach (var ring in style.Descendants().Where(e => e.Name.LocalName == "Border" && (string?)e.Attribute(Xaml + "Name") == "Ring"))
            {
                var margin = (string?)ring.Attribute("Margin") ?? "0";
                if (margin != "0")
                {
                    outside.Add($"{key} ring margin {margin}");
                }
            }
        }

        Assert.True(outside.Count == 0, "Focus rings outside their control: " + string.Join("; ", outside));
    }

    [Fact]
    public void PageTitlesUseTheTitleStyleInsteadOfASize()
    {
        var root = Path.GetFullPath(Path.Combine(ThemesFolder(), ".."));
        var files = new[] { Path.Combine(root, "MainWindow.xaml") }
            .Concat(Directory.GetFiles(Path.Combine(root, "Views"), "*.xaml"));
        var found = files.Where(f => File.ReadAllText(f).Contains("FontSize=\"28\"", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(found.Count == 0, "Titles set by hand instead of TitleText: " + string.Join(", ", found));
    }
}
