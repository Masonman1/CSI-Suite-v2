using System.IO;
using PdfViewer;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace PdfViewer.Tests;

public sealed class PdfPageRendererTests
{
    private static string SamplePath => Path.Combine(AppContext.BaseDirectory, "sample.pdf");

    [Fact]
    public void Load_sample_sets_page_count()
    {
        using var renderer = new PdfPageRenderer();
        renderer.Load(SamplePath);
        Assert.Equal(2, renderer.PageCount);
    }

    [Fact]
    public void Render_zoom_one_is_96_square()
    {
        using var renderer = new PdfPageRenderer();
        renderer.Load(SamplePath);
        var image = renderer.Render(1, 1);
        Assert.Equal(96, image.Width);
        Assert.Equal(96, image.Height);
        Assert.Equal(96 * 96 * 4, image.Pixels.Length);
    }

    [Fact]
    public void Render_zoom_two_is_192_square()
    {
        using var renderer = new PdfPageRenderer();
        renderer.Load(SamplePath);
        var image = renderer.Render(1, 2);
        Assert.Equal(192, image.Width);
        Assert.Equal(192, image.Height);
        Assert.Equal(192 * 192 * 4, image.Pixels.Length);
    }

    [Fact]
    public void Load_missing_file_throws()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        using var renderer = new PdfPageRenderer();
        var error = Assert.Throws<FileNotFoundException>(() => renderer.Load(path));
        Assert.Equal(path, error.FileName);
    }

    [Fact]
    public void Load_invalid_file_throws()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        File.WriteAllText(path, "not a pdf");
        try
        {
            using var renderer = new PdfPageRenderer();
            Assert.Throws<InvalidDataException>(() => renderer.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Dispose_allows_a_new_instance_to_load()
    {
        var first = new PdfPageRenderer();
        first.Load(SamplePath);
        first.Dispose();

        using var second = new PdfPageRenderer();
        second.Load(SamplePath);
        Assert.Equal(2, second.PageCount);
    }
}
