using System.IO;
using System.Windows;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PageFragmentsTests
{
    [Fact]
    public void Fragments_are_returned_with_line_boxes_in_page_coordinates()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(72, 72), page => page.AddText("Hello", 8, 52, "Helvetica", 12))
                .Save(path);
            using var page = new VectorPage();
            page.Open(path);
            var fragments = page.Fragments(1);
            var fragment = Assert.Single(fragments);
            Assert.Equal("Hello", fragment.Text);
            Assert.Equal("Helvetica", fragment.FontName);
            Assert.Equal(12, fragment.FontSize);
            Assert.False(fragment.Bounds.IsEmpty);
            Assert.False(fragment.LineBox.IsEmpty);
            Assert.True(fragment.LineBox.Width > 0 && fragment.LineBox.Height > 0);
            Assert.Equal(fragment.Bounds, fragment.LineBox);
            var size = new Size(PdfUnits.ToDips(72), PdfUnits.ToDips(72));
            var area = new Rect(size);
            Assert.True(area.Contains(fragment.LineBox), $"page {area} missed {fragment.LineBox}");
            Assert.True(fragment.LineBox.Top < size.Height / 2, $"line box {fragment.LineBox} is not in page coordinates");
            Assert.Empty(page.Fragments(0));
            Assert.Empty(page.Fragments(2));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Line_boxes_join_one_baseline_and_keep_the_next_line_apart()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Hello", 72, 520, "Helvetica", 12);
                    page.AddText("World", 160, 520, "Helvetica", 12);
                    page.AddText("Next", 72, 400, "Helvetica", 12);
                })
                .Save(path);
            using var page = new VectorPage();
            page.Open(path);
            var fragments = page.Fragments(1);
            Assert.Equal(3, fragments.Count);
            Assert.Equal("Hello", fragments[0].Text);
            Assert.Equal("World", fragments[1].Text);
            Assert.Equal("Next", fragments[2].Text);
            Assert.Equal(fragments[0].LineBox, fragments[1].LineBox);
            Assert.NotEqual(fragments[0].LineBox, fragments[2].LineBox);
            Assert.True(fragments[0].LineBox.Width > fragments[0].Bounds.Width);
            Assert.True(fragments[0].LineBox.Top < fragments[2].LineBox.Top);
            Assert.False(fragments[2].LineBox.IsEmpty);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
