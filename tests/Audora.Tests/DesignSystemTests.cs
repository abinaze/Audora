using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Audora.Tests;

/// <summary>
/// Keeps the look of the app inside its design system: colours that can be read, a small set of text sizes and corner
/// radii, one definition of each control style, and no resource that points at nothing. The checks read the XAML files.
/// </summary>
public class DesignSystemTests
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

    private static string[] AllXaml() => Directory.GetFiles(AppFolder(), "*.xaml", SearchOption.AllDirectories)
        .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                       && !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
        .ToArray();

    private static Dictionary<string, string> Palette(string theme)
    {
        var document = XDocument.Load(Path.Combine(AppFolder(), "Themes", theme + ".xaml"));
        return document.Root!.Elements()
            .Where(e => e.Name.LocalName == "SolidColorBrush")
            .ToDictionary(e => (string)e.Attribute(Xaml + "Key")!, e => (string)e.Attribute("Color")!);
    }

    private static double Luminance(string hex)
    {
        var value = Convert.ToInt32(hex.TrimStart('#'), 16);
        static double Channel(int c)
        {
            var s = c / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel((value >> 16) & 255) + 0.7152 * Channel((value >> 8) & 255) + 0.0722 * Channel(value & 255);
    }

    private static double Contrast(string first, string second)
    {
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static void AssertContrast(Dictionary<string, string> palette, string theme, string front, string back, double needed)
    {
        var ratio = Contrast(palette[front], palette[back]);
        Assert.True(ratio >= needed, $"{theme}: {front} on {back} is {ratio:0.00}, it needs {needed}.");
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void TextColoursCanBeReadOnEverySurface(string theme)
    {
        var palette = Palette(theme);
        foreach (var front in new[] { "TextBrush", "MutedBrush", "OkBrush", "DangerBrush", "WarnBrush", "AccentTextBrush" })
        {
            foreach (var back in new[] { "BgBrush", "SurfaceBrush", "SurfaceAltBrush" })
            {
                AssertContrast(palette, theme, front, back, 4.5);
            }
        }
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void TextOnFilledButtonsCanBeRead(string theme)
    {
        var palette = Palette(theme);
        AssertContrast(palette, theme, "OnFillBrush", "AccentBrush", 4.5);
        AssertContrast(palette, theme, "OnFillBrush", "DangerFillBrush", 4.5);
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void SlidersAndFocusRingsStandOutFromTheSurface(string theme)
    {
        var palette = Palette(theme);
        AssertContrast(palette, theme, "TrackBrush", "SurfaceBrush", 3.0);
        AssertContrast(palette, theme, "TrackBrush", "BgBrush", 3.0);
        foreach (var back in new[] { "BgBrush", "SurfaceBrush", "SurfaceAltBrush" })
        {
            AssertContrast(palette, theme, "FocusRingBrush", back, 3.0);
        }
    }

    [Fact]
    public void BothThemesDefineTheSameColours()
    {
        Assert.Equal(Palette("Dark").Keys.OrderBy(k => k), Palette("Light").Keys.OrderBy(k => k));
    }

    [Fact]
    public void TextUsesOnlyTheFiveTextSizes()
    {
        var allowed = new HashSet<string> { "12", "14", "16", "20", "22" };
        var found = new List<string>();
        foreach (var path in AllXaml())
        {
            foreach (Match match in Regex.Matches(File.ReadAllText(path), "FontSize=\"([0-9.]+)\""))
            {
                if (!allowed.Contains(match.Groups[1].Value))
                {
                    found.Add($"{Path.GetFileName(path)} {match.Groups[1].Value}");
                }
            }
        }

        Assert.True(found.Count == 0, "Text sizes outside 12, 14, 16, 20 and 22: " + string.Join(", ", found));
    }

    [Fact]
    public void CornersUseOnlyTheFiveRadii()
    {
        var found = new List<string>();
        foreach (var path in AllXaml())
        {
            foreach (Match match in Regex.Matches(File.ReadAllText(path), "CornerRadius=\"([0-9.]+)\""))
            {
                if (!Path.GetFileName(path).Equals("Tokens.xaml", StringComparison.Ordinal))
                {
                    found.Add($"{Path.GetFileName(path)} {match.Groups[1].Value}");
                }
            }
        }

        var literals = found.Where(f => !new[] { " 3", " 10", " 12", " 14", " 16" }.Any(end => f.EndsWith(end, StringComparison.Ordinal))).ToList();
        Assert.True(literals.Count == 0, "Corner radii outside the set: " + string.Join(", ", literals));
    }

    [Fact]
    public void ColoursAreDefinedOnlyInTheThemeAndBrandFiles()
    {
        var found = new List<string>();
        foreach (var path in AllXaml())
        {
            var name = Path.GetFileName(path);
            if (name is "Dark.xaml" or "Light.xaml" or "Brand.xaml")
            {
                continue;
            }

            foreach (Match match in Regex.Matches(File.ReadAllText(path), "#[0-9A-Fa-f]{6,8}\\b"))
            {
                found.Add($"{name} {match.Value}");
            }
        }

        Assert.True(found.Count == 0, "Colours written straight into a screen or control: " + string.Join(", ", found));
    }

    [Fact]
    public void EachStyleIsDefinedOnce()
    {
        // Dark and Light are alternatives that share their names on purpose, so only the shared style files are compared.
        var keys = Directory.GetFiles(Path.Combine(AppFolder(), "Themes"), "*.xaml")
            .Where(path => !Path.GetFileName(path).Equals("Dark.xaml", StringComparison.Ordinal)
                           && !Path.GetFileName(path).Equals("Light.xaml", StringComparison.Ordinal))
            .SelectMany(path => Regex.Matches(File.ReadAllText(path), "x:Key=\"(\\w+)\"").Select(m => m.Groups[1].Value))
            .GroupBy(key => key)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        Assert.True(keys.Count == 0, "Defined more than once: " + string.Join(", ", keys));
    }

    [Fact]
    public void EveryResourceThatIsUsedIsDefined()
    {
        var files = AllXaml().Select(path => File.ReadAllText(path)).ToList();
        var defined = files
            .SelectMany(text => Regex.Matches(text, "x:Key=\"(\\w+)\"").Select(m => m.Groups[1].Value))
            .ToHashSet();
        var missing = files
            .SelectMany(text => Regex.Matches(text, "\\{(?:Static|Dynamic)Resource\\s+(\\w+)\\}").Select(m => m.Groups[1].Value))
            .Where(key => !defined.Contains(key))
            .Distinct()
            .ToList();

        Assert.True(missing.Count == 0, "Used but never defined: " + string.Join(", ", missing));
    }

    [Fact]
    public void StyleFilesHaveNamesThatSayWhatTheyHold()
    {
        var numbered = Directory.GetFiles(Path.Combine(AppFolder(), "Themes"), "*.xaml")
            .Select(path => Path.GetFileName(path))
            .Where(name => Regex.IsMatch(name, "\\d\\.xaml$"))
            .ToList();

        Assert.True(numbered.Count == 0, "Numbered style files: " + string.Join(", ", numbered));
    }
}
