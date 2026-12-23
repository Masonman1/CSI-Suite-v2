using System.IO;
using System.Windows;
using System.Windows.Controls;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ContinuousViewTests
{
    [Fact]
    public void Toggle_enters_continuous_mode_and_stores_offset_with_uniform_zoom()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.Equal(Visibility.Visible, pane.Continuous.Scroll.Visibility);
                Assert.Equal(Visibility.Collapsed, pane.Page.Visibility);
                Assert.IsType<ItemsControl>(pane.Continuous.Scroll.Content);
                Assert.Equal(2, pane.Continuous.Pages.Items.Count);
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(pane.Continuous.Offset > 0);
                Assert.Equal(2, pane.View.Page);
                Assert.Equal(pane.Continuous.Zoom, pane.View.Zoom);
                Assert.Equal(pane.Continuous.Offset, pane.View.Offset, 3);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(Visibility.Visible, pane.Page.Visibility);
                Assert.Equal(Visibility.Collapsed, pane.Continuous.Scroll.Visibility);
            });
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
    public void Clip_render_returns_a_smaller_bitmap_than_the_full_page()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var pdf = File.ReadAllBytes(path);
            var full = PageBitmap.Render(pdf, 1, BitmapDpi.Default);
            var clip = PageBitmap.RenderClip(pdf, 1, BitmapDpi.Default, new Rect(0, 0, full.Size.Width, full.Size.Height / 4));
            Assert.True(clip.Image.PixelHeight < full.Image.PixelHeight);
            Assert.True(clip.Clip.Height < full.Size.Height);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static DocumentPane LaidOutPane()
    {
        var page = new SurfacePageView();
        var root = new Grid();
        root.Children.Add(page);
        root.Measure(new Size(400, 500));
        root.Arrange(new Rect(0, 0, 400, 500));
        page.Measure(new Size(400, 500));
        page.Arrange(new Rect(0, 0, 400, 500));
        var store = new UIPersistence(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json"));
        var pane = new DocumentPane(root, page, store, DocumentViewStore.Primary);
        root.Measure(new Size(400, 500));
        root.Arrange(new Rect(0, 0, 400, 500));
        pane.Continuous.Scroll.Measure(new Size(400, 500));
        pane.Continuous.Scroll.Arrange(new Rect(0, 0, 400, 500));
        return pane;
    }
}
