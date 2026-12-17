using Xunit;

namespace ArchScanner.Tests;

public sealed class CopiedHelperTests
{
    private const string Copy =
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

    private const string SameCopy =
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

    private const string Different =
        """
        namespace Demo;

        public static class Beta
        {
            public static int NormalizeNote(string value)
            {
                var trimmed = value.Trim();
                var lower = trimmed.ToLowerInvariant();
                return lower.Length;
            }
        }
        """;

    [Fact]
    public void Reports_a_copied_helper()
    {
        var root = Fixture.Create(
            ("src/Apps/Demo/Alpha.cs", Copy),
            ("src/Apps/Demo/Beta.cs", SameCopy));
        try
        {
            var findings = Scan.Tree(root);
            var copied = findings.Where(finding => finding.Rule == "copied-helper").ToArray();
            Assert.Single(copied);
            Assert.Contains("Alpha.NormalizeNote", copied[0].Text, StringComparison.Ordinal);
            Assert.Contains("Beta.NormalizeNote", copied[0].Text, StringComparison.Ordinal);
        }
        finally
        {
            Fixture.Delete(root);
        }
    }

    [Fact]
    public void Reports_a_copied_instance_method()
    {
        const string alpha =
            """
            namespace Demo;

            public sealed class Alpha
            {
                public int NormalizeNote(string value)
                {
                    var trimmed = value.Trim();
                    var upper = trimmed.ToUpperInvariant();
                    return upper.Length + trimmed.Length;
                }
            }
            """;
        const string beta =
            """
            namespace Demo;

            public sealed class Beta
            {
                public int NormalizeNote(string value)
                {
                    var trimmed = value.Trim();
                    var upper = trimmed.ToUpperInvariant();
                    return upper.Length + trimmed.Length;
                }
            }
            """;
        var root = Fixture.Create(
            ("src/Apps/Demo/Alpha.cs", alpha),
            ("src/Apps/Demo/Beta.cs", beta));
        try
        {
            var copied = Scan.Tree(root).Where(finding => finding.Rule == "copied-helper").ToArray();
            Assert.Single(copied);
            Assert.Contains("Alpha.NormalizeNote", copied[0].Text, StringComparison.Ordinal);
            Assert.Contains("Beta.NormalizeNote", copied[0].Text, StringComparison.Ordinal);
        }
        finally
        {
            Fixture.Delete(root);
        }
    }

    [Fact]
    public void Reports_a_renamed_copied_helper()
    {
        const string alpha =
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
        const string beta =
            """
            namespace Demo;

            public static class Beta
            {
                public static int FormatNote(string value)
                {
                    var trimmed = value.Trim();
                    var upper = trimmed.ToUpperInvariant();
                    return upper.Length + trimmed.Length;
                }
            }
            """;
        var root = Fixture.Create(
            ("src/Apps/Demo/Alpha.cs", alpha),
            ("src/Apps/Demo/Beta.cs", beta));
        try
        {
            var copied = Scan.Tree(root).Where(finding => finding.Rule == "copied-helper").ToArray();
            Assert.Single(copied);
            Assert.Contains("NormalizeNote", copied[0].Text, StringComparison.Ordinal);
            Assert.Contains("FormatNote", copied[0].Text, StringComparison.Ordinal);
        }
        finally
        {
            Fixture.Delete(root);
        }
    }

    [Fact]
    public void Stays_silent_on_clean_code()
    {
        var root = Fixture.Create(
            ("src/Apps/Demo/Alpha.cs", Copy),
            ("src/Apps/Demo/Beta.cs", Different));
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
