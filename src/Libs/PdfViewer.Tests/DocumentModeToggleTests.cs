using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PdfLibrary.Builder;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class DocumentModeToggleTests
{
    [Fact]
    public void Toggle_re_renders_the_single_page()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-mode-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    var toggle = Assert.IsType<Button>(window.FindName("RenderModeButton"));
                    Assert.False(toggle.IsEnabled);
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(1) && session.Pages[1].IsRendered, 10000);
                    Assert.True(toggle.IsEnabled);
                    Assert.Equal("Vector", toggle.Content);
                    Assert.True(session.VectorMode);
                    Assert.False(session.Pages[1].IsBitmap);
                    var zoom = Assert.IsType<SurfacePageView>(window.FindName("PageView")).Zoom();

                    toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(1) && session.Pages[1].IsRendered && session.Pages[1].IsBitmap, 10000);
                    Assert.False(session.VectorMode);
                    Assert.Equal("Bitmap", toggle.Content);
                    Assert.True(session.Pages[1].IsBitmap);
                    Assert.Equal(BitmapDpi.Default, session.Pages[1].Dpi);
                    Assert.IsType<ImageDrawing>(session.Pages[1].Content.Children[0]);
                    Assert.Equal(zoom, Assert.IsType<SurfacePageView>(window.FindName("PageView")).Zoom());

                    toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(1) && session.Pages[1].IsRendered && !session.Pages[1].IsBitmap, 10000);
                    Assert.True(session.VectorMode);
                    Assert.Equal("Vector", toggle.Content);
                    Assert.IsType<DrawingGroup>(session.Pages[1].Content.Children[0]);
                }
                finally
                {
                    window.Close();
                }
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
    public void Toggle_re_renders_visible_continuous_pages()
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
                var pane = DocumentPaneTabs.LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var first = ContinuousPaneView.Visual(pane, 1);
                Assert.NotNull(first);
                Assert.NotNull(first.Surface);
                Assert.True(first.Surface.IsRendered);
                Assert.False(first.Surface.IsBitmap);
                Assert.Null(first.ClipImage);
                var offset = ContinuousPaneView.Offset(pane);

                session.ToggleVectorMode();
                pane.RefreshPages();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.False(session.VectorMode);
                foreach (var clip in ContinuousPaneView.VisibleClips(pane))
                {
                    var visual = ContinuousPaneView.Visual(pane, clip.Page);
                    Assert.NotNull(visual);
                    Assert.NotNull(visual.ClipImage);
                }

                Assert.Equal(offset, ContinuousPaneView.Offset(pane), 3);

                session.ToggleVectorMode();
                pane.RefreshPages();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.True(session.VectorMode);
                foreach (var clip in ContinuousPaneView.VisibleClips(pane))
                {
                    var visual = ContinuousPaneView.Visual(pane, clip.Page);
                    Assert.NotNull(visual);
                    Assert.Null(visual.ClipImage);
                    Assert.NotNull(visual.Surface);
                    Assert.True(visual.Surface.IsRendered);
                    Assert.False(visual.Surface.IsBitmap);
                }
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
    public void Two_sessions_keep_separate_modes()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-mode-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .Save(firstPath);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(secondPath);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(firstPath));
                    var first = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => first.Pages.ContainsKey(1) && first.Pages[1].IsRendered, 10000);
                    ViewerTestHost.Await(window.OpenDocumentAsync(secondPath));
                    var second = Assert.IsType<DocumentSession>(window.Session);
                    Assert.NotSame(first, second);
                    ViewerTestHost.Until(() => second.Pages.ContainsKey(1) && second.Pages[1].IsRendered, 10000);
                    var toggle = Assert.IsType<Button>(window.FindName("RenderModeButton"));
                    Assert.Equal("Vector", toggle.Content);

                    toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => second.Pages.ContainsKey(1) && second.Pages[1].IsRendered && second.Pages[1].IsBitmap, 10000);
                    Assert.False(second.VectorMode);
                    Assert.True(first.VectorMode);
                    Assert.False(first.Pages[1].IsBitmap);
                    Assert.Equal("Bitmap", toggle.Content);

                    DocumentPaneTabs.SelectTab(DocumentPaneTabs.HostStrip(window), 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, first), 10000);
                    Assert.Equal("Vector", toggle.Content);
                    Assert.True(first.VectorMode);
                    Assert.False(second.VectorMode);
                }
                finally
                {
                    window.Close();
                }
            });
        }
        finally
        {
            if (File.Exists(firstPath))
            {
                File.Delete(firstPath);
            }

            if (File.Exists(secondPath))
            {
                File.Delete(secondPath);
            }
        }
    }

    [Fact]
    public void Retained_page_follows_the_new_mode()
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
                var pane = DocumentPaneTabs.LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.False(session.Pages[2].IsBitmap);
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(session.Pages.ContainsKey(2));
                Assert.True(session.Pages[2].IsRendered);
                Assert.False(session.Pages[2].IsBitmap);

                session.ToggleVectorMode();
                pane.RefreshPages();
                ViewerTestHost.Await(pane.Ready);
                Assert.False(session.VectorMode);
                Assert.True(session.Pages[1].IsRendered);
                Assert.True(session.Pages[1].IsBitmap);
                if (session.Pages.TryGetValue(2, out var retained))
                {
                    Assert.False(retained.IsRendered && !retained.IsBitmap);
                }

                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(session.Pages[2].IsRendered);
                Assert.True(session.Pages[2].IsBitmap);
                Assert.IsType<ImageDrawing>(session.Pages[2].Content.Children[0]);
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
}
