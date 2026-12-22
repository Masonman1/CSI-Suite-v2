using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class ViewStateHostTests
{
    [Fact]
    public void Startup_apply_view_fits_the_page_and_writes_document_state()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && view.RenderSize.Height > 0 && session.Pages[1].IsRendered);
                    AssertFitted(view, session, 1);
                    Assert.True(session.Views.TryGet(1, out var state));
                    Assert.Equal(view.Zoom(), state.Scale);
                    var size = session.PageSize(1);
                    Assert.Equal(size.Width / 2, state.Center.X, 3);
                    Assert.Equal(size.Height / 2, state.Center.Y, 3);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Single_pane_page_change_applies_view_and_does_not_write_pan_or_zoom()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Views.TryGet(1, out _));
                    Assert.True(session.Views.TryGet(1, out var first));
                    view.ZoomIn();
                    view.SetHand(true);
                    view.Press(new Point(8, 6), 1);
                    view.Move(new Point(28, 26));
                    view.Release(new Point(28, 26));
                    Assert.True(session.Views.TryGet(1, out var afterPan));
                    Assert.Equal(first, afterPan);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && session.Views.TryGet(2, out _));
                    AssertFitted(view, session, 2);
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "1" && session.Pages[1].IsRendered);
                    ViewerTestHost.Until(() => Math.Abs(view.Zoom() - first.Scale) < 0.001);
                    Assert.Equal(first.Scale, view.Zoom());
                    Assert.Equal(first.Center.X, view.Center().X, 3);
                    Assert.Equal(first.Center.Y, view.Center().Y, 3);
                    Assert.True(session.Views.TryGet(1, out var restored));
                    Assert.Equal(first, restored);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }

    private static void AssertFitted(SurfacePageView view, DocumentSession session, int page)
    {
        var size = session.PageSize(page);
        var zoom = view.Zoom();
        var fittedWidth = zoom * size.Width;
        var fittedHeight = zoom * size.Height;
        Assert.True(fittedWidth <= view.RenderSize.Width + 1);
        Assert.True(fittedHeight <= view.RenderSize.Height + 1);
        Assert.True(Math.Abs(fittedWidth - view.RenderSize.Width) < 1.5
            || Math.Abs(fittedHeight - view.RenderSize.Height) < 1.5);
        var camera = view.Camera();
        Assert.Equal((view.RenderSize.Width - fittedWidth) / 2, camera.PanX, 3);
        Assert.Equal((view.RenderSize.Height - fittedHeight) / 2, camera.PanY, 3);
    }
}
