using System.IO;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class WithinPageOffsetTests
{
    [Fact]
    public void Clamp_keeps_an_offset_inside_the_page()
    {
        Assert.Equal(0, WithinPageOffset.Clamp(0, 200), 3);
        Assert.Equal(40, WithinPageOffset.Clamp(40, 200), 3);
        Assert.Equal(200, WithinPageOffset.Clamp(200, 200), 3);
    }

    [Fact]
    public void Clamp_holds_a_negative_offset_at_the_top_and_a_past_bottom_offset_at_the_bottom()
    {
        Assert.Equal(0, WithinPageOffset.Clamp(-12, 200), 3);
        Assert.Equal(200, WithinPageOffset.Clamp(240, 200), 3);
        Assert.Equal(200, WithinPageOffset.Clamp(200.5, 200), 3);
    }

    [Fact]
    public void Clamp_is_called_only_from_SetPosition()
    {
        var pane = RepoFile("src/Libs/PdfViewer/Surface/DocumentPane.cs");
        var setPosition = MethodBody(pane, "public void SetPosition(Position position)");
        Assert.Equal(1, Count(setPosition, "WithinPageOffset.Clamp"));
        Assert.Equal(1, Count(pane, "WithinPageOffset.Clamp"));
        Assert.Equal(0, Count(RepoFile("src/Libs/PdfViewer/Surface/ViewportPages.cs"), "WithinPageOffset.Clamp"));
        foreach (var path in Directory.GetFiles(RepoDirectory("src/Libs/PdfViewer"), "*.cs", SearchOption.AllDirectories))
        {
            if (path.EndsWith("DocumentPane.cs", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith("WithinPageOffset.cs", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Assert.Equal(0, Count(File.ReadAllText(path), "WithinPageOffset.Clamp"));
        }
    }

    private static string MethodBody(string source, string signature)
    {
        var start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0);
        var open = source.IndexOf('{', start);
        Assert.True(open >= 0);
        var depth = 0;
        for (var index = open; index < source.Length; index++)
        {
            if (source[index] == '{')
            {
                depth++;
            }
            else if (source[index] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return source.Substring(open, index - open + 1);
                }
            }
        }

        throw new InvalidOperationException("Unclosed " + signature);
    }

    private static int Count(string source, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static string RepoFile(string relative)
    {
        return File.ReadAllText(Path.Combine(RepoDirectory(relative)));
    }

    private static string RepoDirectory(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate) || Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Missing " + relative);
    }
}
