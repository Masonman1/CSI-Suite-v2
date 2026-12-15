using System.IO;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PdfTargetNameTests
{
    [Fact]
    public void Save_uses_the_current_file_name_or_the_default()
    {
        var path = Path.Combine("docs", "report.pdf");
        var directory = Path.Combine("docs", "folder") + Path.DirectorySeparatorChar;

        Assert.Equal("document.pdf", PdfTargetName.Save(null));
        Assert.Equal("document.pdf", PdfTargetName.Save("  "));
        Assert.Equal("document.pdf", PdfTargetName.Save(directory));
        Assert.Equal("report.pdf", PdfTargetName.Save(path));
    }

    [Fact]
    public void Extract_uses_the_stem_or_the_default()
    {
        var path = Path.Combine("docs", "report.pdf");
        var directory = Path.Combine("docs", "folder") + Path.DirectorySeparatorChar;

        Assert.Equal("extract.pdf", PdfTargetName.Extract(null));
        Assert.Equal("extract.pdf", PdfTargetName.Extract(" "));
        Assert.Equal("extract.pdf", PdfTargetName.Extract(directory));
        Assert.Equal("report extract.pdf", PdfTargetName.Extract(path));
    }
}
