using Xunit;

namespace ArchScanner.Tests;

public sealed class OtherRuleTests
{
    [Fact]
    public void Reports_a_magic_ui_number_and_ignores_theme_sources()
    {
        var root = Fixture.Create(
            ("src/Libs/Common.UI/Themes/Theme.xaml",
                """
                <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                    <sys:Double x:Key="App.FontSize">16</sys:Double>
                </ResourceDictionary>
                """),
            ("src/Apps/Demo/MainWindow.xaml",
                """
                <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                        FontSize="15"
                        Padding="0"
                        Margin="{StaticResource App.Padding}">
                </Window>
                """));
        try
        {
            var findings = Scan.Tree(root);
            var magic = Assert.Single(findings);
            Assert.Equal("magic-number", magic.Rule);
            Assert.Contains("FontSize", magic.Text, StringComparison.Ordinal);
            Assert.Contains("15", magic.Text, StringComparison.Ordinal);
        }
        finally
        {
            Fixture.Delete(root);
        }
    }

    [Fact]
    public void Reports_a_library_catch_outside_the_boundary()
    {
        var root = Fixture.Create(("src/Libs/Demo/Worker.cs",
            """
            namespace Demo;

            public static class Worker
            {
                public static int Run()
                {
                    return Hidden();
                }

                private static int Hidden()
                {
                    try
                    {
                        return Run();
                    }
                    catch (Exception)
                    {
                        return 0;
                    }
                }
            }
            """));
        try
        {
            var findings = Scan.Tree(root);
            var caught = Assert.Single(findings, finding => finding.Rule == "catch-boundary");
            Assert.Contains("Worker.Hidden", caught.Text, StringComparison.Ordinal);
            var broad = Assert.Single(findings, finding => finding.Rule == "broad-catch");
            Assert.Contains("Worker.Hidden", broad.Text, StringComparison.Ordinal);
            Assert.Equal(2, findings.Count);
        }
        finally
        {
            Fixture.Delete(root);
        }
    }

    [Fact]
    public void Allows_a_public_library_boundary_and_a_rethrow()
    {
        var root = Fixture.Create(("src/Libs/Demo/Worker.cs",
            """
            namespace Demo;

            public static class Worker
            {
                public static int Run()
                {
                    try
                    {
                        return 1;
                    }
                    catch (Exception)
                    {
                        return 0;
                    }
                }

                private static int Step()
                {
                    try
                    {
                        return Run();
                    }
                    catch (Exception)
                    {
                        throw;
                    }
                }
            }
            """));
        try
        {
            Assert.DoesNotContain(Scan.Tree(root), finding => finding.Rule == "catch-boundary");
        }
        finally
        {
            Fixture.Delete(root);
        }
    }

    [Fact]
    public void Reports_a_public_type_defined_twice()
    {
        const string first =
            """
            namespace Demo;

            public static class Note
            {
                public static int Length(string value)
                {
                    return value.Trim().Length;
                }
            }
            """;
        const string second =
            """
            namespace Demo;

            public static class Note
            {
                public static int Width(string value)
                {
                    return value.Trim().Length + 1;
                }
            }
            """;
        var root = Fixture.Create(
            ("src/Apps/Demo/Note.cs", first),
            ("src/Apps/Demo/NoteCopy.cs", second));
        try
        {
            Assert.Contains(Scan.Tree(root), finding => finding.Rule == "one-owner" && finding.Text.Contains("Demo.Note", StringComparison.Ordinal));
        }
        finally
        {
            Fixture.Delete(root);
        }
    }
}
