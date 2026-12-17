using Xunit;

namespace ArchScanner.Tests;

public sealed class DeadCodeTests
{
    [Fact]
    public void Reports_an_unused_private_method()
    {
        var root = Fixture.Create(("src/Apps/Demo/Alpha.cs",
            """
            namespace Demo;

            public static class Alpha
            {
                public static int Run(string value)
                {
                    var trimmed = value.Trim();
                    return trimmed.Length;
                }

                private static int Forgotten(string value)
                {
                    var trimmed = value.Trim();
                    var upper = trimmed.ToUpperInvariant();
                    return upper.Length + trimmed.Length;
                }
            }
            """));
        try
        {
            var findings = Scan.Tree(root);
            var dead = Assert.Single(findings);
            Assert.Equal("dead-code", dead.Rule);
            Assert.Contains("unused private method", dead.Text, StringComparison.Ordinal);
            Assert.Contains("Forgotten", dead.Text, StringComparison.Ordinal);
        }
        finally
        {
            Fixture.Delete(root);
        }
    }

    [Fact]
    public void Reports_an_unreachable_branch()
    {
        var root = Fixture.Create(("src/Apps/Demo/Alpha.cs",
            """
            namespace Demo;

            public static class Alpha
            {
                public static int Run()
                {
                    return 1;
                    var trimmed = "x".Trim();
                    return trimmed.Length;
                }
            }
            """));
        try
        {
            var findings = Scan.Tree(root);
            Assert.Contains(findings, finding => finding.Rule == "dead-code" && finding.Text.Contains("unreachable branch", StringComparison.Ordinal));
        }
        finally
        {
            Fixture.Delete(root);
        }
    }

    [Fact]
    public void Stays_silent_when_the_private_method_is_called()
    {
        var root = Fixture.Create(("src/Apps/Demo/Alpha.cs",
            """
            namespace Demo;

            public static class Alpha
            {
                public static int Run(string value)
                {
                    return Kept(value);
                }

                private static int Kept(string value)
                {
                    var trimmed = value.Trim();
                    var upper = trimmed.ToUpperInvariant();
                    return upper.Length + trimmed.Length;
                }
            }
            """));
        try
        {
            Assert.Empty(Scan.Tree(root));
        }
        finally
        {
            Fixture.Delete(root);
        }
    }
}
