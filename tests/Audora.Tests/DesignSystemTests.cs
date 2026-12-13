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

    private static List<string> AllKeys(string theme)
    {
        var document = XDocument.Load(Path.Combine(AppFolder(), "Themes", theme + ".xaml"));
        return document.Root!.Elements().Select(e => (string)e.Attribute(Xaml + "Key")!).OrderBy(k => k, StringComparer.Ordinal).ToList();
    }

    private static (int A, int R, int G, int B) Parse(string hex)
    {
        var text = hex.TrimStart('#');
        if (text.Length == 6)
        {
            text = "FF" + text;
        }

        var value = Convert.ToUInt32(text, 16);
        return ((int)((value >> 24) & 255), (int)((value >> 16) & 255), (int)((value >> 8) & 255), (int)(value & 255));
    }

    // Lays a see-through colour over a solid one and returns the colour you would see.
    private static string Over(string top, string below)
    {
        var t = Parse(top);
        var b = Parse(below);
        var k = t.A / 255.0;
        static int Mix(int x, int y, double k) => (int)Math.Round(x * k + y * (1 - k), MidpointRounding.ToEven);
        return $"#{Mix(t.R, b.R, k):X2}{Mix(t.G, b.G, k):X2}{Mix(t.B, b.B, k):X2}";
    }

    private static string Blend(string top, string below, double weight)
    {
        var t = Parse(top);
        var b = Parse(below);
        static int Mix(int x, int y, double k) => (int)Math.Round(x * k + y * (1 - k), MidpointRounding.ToEven);
        return $"#{Mix(t.R, b.R, weight):X2}{Mix(t.G, b.G, weight):X2}{Mix(t.B, b.B, weight):X2}";
    }

    private static double Luminance(string hex)
    {
        var c = Parse(hex);
        static double Channel(int v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    private static double Contrast(string first, string second)
    {
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>
    /// The glass is see-through, so every check is made over two backdrops: the plain window colour and the window colour
    /// with the accent glow at its strongest (the glow brushes in the theme files never go above these weights).
    /// </summary>
    private static List<(string Backdrop, string Glass, string RaisedGlass)> Backdrops(Dictionary<string, string> palette, string theme)
    {
        var strongestGlow = theme == "Dark" ? 0.30 : 0.15;
        var list = new List<(string, string, string)>();
        foreach (var backdrop in new[] { palette["BgBrush"], Blend(palette["AccentBrush"], palette["BgBrush"], strongestGlow) })
        {
            list.Add((backdrop, Over(palette["SurfaceBrush"], backdrop), Over(palette["SurfaceAltBrush"], backdrop)));
        }

        return list;
    }

    private static void AssertContrast(string theme, string what, string front, string back, double needed)
    {
        var ratio = Contrast(front, back);
        Assert.True(ratio >= needed, $"{theme}: {what} is {ratio:0.00}, it needs {needed}.");
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void TextColoursCanBeReadOnEverySurface(string theme)
    {
        var palette = Palette(theme);
        foreach (var front in new[] { "TextBrush", "MutedBrush", "OkBrush", "DangerBrush", "WarnBrush", "AccentTextBrush" })
        {
            foreach (var (backdrop, glass, raised) in Backdrops(palette, theme))
            {
                foreach (var back in new[] { backdrop, glass, raised })
                {
                    AssertContrast(theme, $"{front} on {back}", palette[front], back, 4.5);
                }
            }
        }
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void TheChosenPageInTheSidebarCanBeRead(string theme)
    {
        var palette = Palette(theme);
        foreach (var (_, glass, _) in Backdrops(palette, theme))
        {
            var tinted = Over(palette["AccentSoftBrush"], glass);
            AssertContrast(theme, $"AccentTextBrush on {tinted}", palette["AccentTextBrush"], tinted, 4.5);
            AssertContrast(theme, $"TextBrush on {tinted}", palette["TextBrush"], tinted, 4.5);
        }
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void TextOnFilledButtonsCanBeRead(string theme)
    {
        var palette = Palette(theme);
        AssertContrast(theme, "OnFillBrush on AccentBrush", palette["OnFillBrush"], palette["AccentBrush"], 4.5);
        AssertContrast(theme, "OnFillBrush on DangerFillBrush", palette["OnFillBrush"], palette["DangerFillBrush"], 4.5);
    }

    [Fact]
    public void TextOnThePrimaryButtonCanBeReadAtBothEndsOfItsGradient()
    {
        var document = XDocument.Load(Path.Combine(AppFolder(), "Themes", "Brand.xaml"));
        var gradient = document.Root!.Elements().Single(e => (string?)e.Attribute(Xaml + "Key") == "PrimaryGradientBrush");
        foreach (var stop in gradient.Elements())
        {
            AssertContrast("Brand", $"white on {(string)stop.Attribute("Color")!}", "#FFFFFF", (string)stop.Attribute("Color")!, 4.5);
        }
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void SlidersAndFocusRingsStandOutFromTheGlass(string theme)
    {
        var palette = Palette(theme);
        foreach (var (backdrop, glass, raised) in Backdrops(palette, theme))
        {
            AssertContrast(theme, $"TrackBrush on {glass}", palette["TrackBrush"], glass, 3.0);
            AssertContrast(theme, $"TrackBrush on {backdrop}", palette["TrackBrush"], backdrop, 3.0);
            foreach (var back in new[] { backdrop, glass, raised })
            {
                AssertContrast(theme, $"FocusRingBrush on {back}", palette["FocusRingBrush"], back, 3.0);
            }
        }
    }

    [Fact]
    public void BothThemesDefineTheSameColours()
    {
        Assert.Equal(AllKeys("Dark"), AllKeys("Light"));
    }

    [Fact]
    public void TextUsesOnlyTheFiveTextSizes()
    {
        var allowed = new HashSet<string> { "12", "14", "16", "20", "28" };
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

        Assert.True(found.Count == 0, "Text sizes outside 12, 14, 16, 20 and 28: " + string.Join(", ", found));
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

        var literals = found.Where(f => !new[] { " 3", " 12", " 16", " 24", " 100" }.Any(end => f.EndsWith(end, StringComparison.Ordinal))).ToList();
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

    [Fact]
    public void ScreenTextIsShort()
    {
        var tooLong = new List<string>();
        foreach (var path in AllXaml())
        {
            if (path.Contains(Path.DirectorySeparatorChar + "Themes" + Path.DirectorySeparatorChar))
            {
                continue;
            }

            var lines = File.ReadAllLines(path);
            for (var i = 0; i < lines.Length; i++)
            {
                foreach (Match match in Regex.Matches(lines[i], "\\b(Text|Content|ToolTip|Tag)=\"([^\"{][^\"]*)\""))
                {
                    var words = match.Groups[2].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
                    var limit = match.Groups[1].Value switch { "ToolTip" => 30, "Tag" => 45, _ => 20 };
                    if (words > limit)
                    {
                        tooLong.Add($"{Path.GetFileName(path)}:{i + 1} has {words} words (limit {limit})");
                    }
                }
            }
        }

        Assert.True(tooLong.Count == 0, "Text that is too long: " + string.Join("; ", tooLong));
    }

    [Fact]
    public void MessagesBuiltInCodeAreShort()
    {
        var root = Path.GetFullPath(Path.Combine(AppFolder(), "..", ".."));
        var tooLong = new List<string>();
        foreach (var path in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            if (path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                || path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            {
                continue;
            }

            var lines = File.ReadAllLines(path);
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (Match match in Regex.Matches(lines[i], "\"((?:[^\"\\\\]|\\\\.)*)\""))
                {
                    var plain = Regex.Replace(match.Groups[1].Value, "\\{[^}]*\\}", "X");
                    var words = plain.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
                    if (words > 30)
                    {
                        tooLong.Add($"{Path.GetFileName(path)}:{i + 1} has {words} words");
                    }
                }
            }
        }

        Assert.True(tooLong.Count == 0, "Messages that are too long (limit 30 words): " + string.Join("; ", tooLong));
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void TheTitleBarMatchesTheTopOfTheBackdrop(string theme)
    {
        var document = XDocument.Load(Path.Combine(AppFolder(), "Themes", theme + ".xaml"));
        var caption = document.Root!.Elements().Single(e => (string?)e.Attribute(Xaml + "Key") == "CaptionBrush");
        var backdrop = document.Root!.Elements().Single(e => (string?)e.Attribute(Xaml + "Key") == "BackdropBrush");
        var top = backdrop.Elements().First(e => e.Name.LocalName == "GradientStop");

        Assert.Equal((string)top.Attribute("Color")!, (string)caption.Attribute("Color")!, ignoreCase: true);
    }
}
