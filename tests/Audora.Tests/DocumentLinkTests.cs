using System.Text.RegularExpressions;

namespace Audora.Tests;

/// <summary>Links between the written documents must lead somewhere.</summary>
public class DocumentLinkTests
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

    [Fact]
    public void EveryRelativeLinkInTheDocumentsPointsAtAFile()
    {
        var root = Root();
        var documents = Directory.GetFiles(root, "*.md", SearchOption.TopDirectoryOnly)
            .Concat(Directory.GetFiles(Path.Combine(root, "docs"), "*.md"))
            .ToList();
        var broken = new List<string>();

        foreach (var document in documents)
        {
            var text = File.ReadAllText(document);
            foreach (Match match in Regex.Matches(text, "(?:\\]\\(|src=\")([^)\"#]+)"))
            {
                var target = match.Groups[1].Value.Trim();
                if (target.StartsWith("http", StringComparison.OrdinalIgnoreCase) || target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(document)!, target));
                if (!File.Exists(path) && !Directory.Exists(path))
                {
                    broken.Add($"{Path.GetFileName(document)} links to {target}");
                }
            }
        }

        Assert.True(broken.Count == 0, "Broken links: " + string.Join("; ", broken));
    }
}
