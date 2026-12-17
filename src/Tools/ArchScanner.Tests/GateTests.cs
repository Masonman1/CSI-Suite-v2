using Xunit;

namespace ArchScanner.Tests;

public sealed class GateTests
{
    private const string Alpha =
        """
        namespace Demo;

        public static class Alpha
        {
            public static int NormalizeNote(string value)
            {
                var trimmed = value.Trim();
                var upper = trimmed.ToUpperInvariant();
                return upper.Length + trimmed.Length;
            }
        }
        """;

    private const string Beta =
        """
        namespace Demo;

        public static class Beta
        {
            public static int NormalizeNote(string value)
            {
                var trimmed = value.Trim();
                var upper = trimmed.ToUpperInvariant();
                return upper.Length + trimmed.Length;
            }
        }
        """;

    [Fact]
    public void Diff_reports_a_copied_helper_in_the_change()
    {
        var root = Fixture.Create(
            ("src/Apps/Demo/Alpha.cs", Alpha),
            ("src/Apps/Demo/Beta.cs", Beta));
        try
        {
            var diff = Fixture.AddedFile("src/Apps/Demo/Beta.cs", Beta);
            var output = new StringWriter();
            var code = Command.Execute(
                new[] { "--diff", "-", "--root", root },
                output,
                new StringReader(diff));
            Assert.Equal(1, code);
            Assert.Contains("copied-helper", output.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            Fixture.Delete(root);
        }
    }

    [Fact]
    public void Diff_stays_silent_when_the_change_does_not_touch_the_copy()
    {
        var root = Fixture.Create(
            ("src/Apps/Demo/Alpha.cs", Alpha),
            ("src/Apps/Demo/Beta.cs", Beta),
            ("src/Apps/Demo/Note.cs",
                """
                namespace Demo;

                public static class Note
                {
                    public static int Length(string value)
                    {
                        var trimmed = value.Trim();
                        return trimmed.Length + 1;
                    }
                }
                """));
        try
        {
            var diff = Fixture.AddedFile(
                "src/Apps/Demo/Note.cs",
                File.ReadAllText(Path.Combine(root, "src", "Apps", "Demo", "Note.cs")));
            var output = new StringWriter();
            var code = Command.Execute(
                new[] { "--diff", "-", "--root", root },
                output,
                new StringReader(diff));
            Assert.Equal(0, code);
            Assert.Equal("", output.ToString());
        }
        finally
        {
            Fixture.Delete(root);
        }
    }

    [Fact]
    public void Scanner_sources_are_clean()
    {
        var root = Path.Combine(RepoRoot(), "src", "Tools", "ArchScanner");
        var output = new StringWriter();
        var code = Command.Execute(new[] { "--tree", root }, output, TextReader.Null);
        Assert.True(code == 0, output.ToString());
    }

    [Fact]
    public void Clean_diff_exits_zero()
    {
        var output = new StringWriter();
        var code = Command.Execute(
            new[] { "--diff", "-", "--root", RepoRoot() },
            output,
            new StringReader(string.Empty));
        Assert.True(code == 0, output.ToString());
        Assert.Equal(string.Empty, output.ToString());
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "CSI.Suite.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("CSI.Suite.sln was not found.");
    }
}
