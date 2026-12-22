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
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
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
    public void Single_pane_page_change_writes_pan_and_zoom_and_restores_them()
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
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Views.TryGet(1, out _));
                    view.ZoomIn();
                    view.SetHand(true);
                    view.Press(new Point(8, 6), 1);
                    view.Move(new Point(28, 26));
                    view.Release(new Point(28, 26));
                    Assert.True(session.Views.TryGet(1, out var written));
                    Assert.Equal(view.Zoom(), written.Scale);
                    Assert.Equal(view.Center().X, written.Center.X, 3);
                    Assert.Equal(view.Center().Y, written.Center.Y, 3);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && session.Views.TryGet(2, out _));
                    AssertFitted(view, session, 2);
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "1" && session.Pages[1].IsRendered);
                    ViewerTestHost.Until(() => Math.Abs(view.Zoom() - written.Scale) < 0.001);
                    Assert.Equal(written.Scale, view.Zoom());
                    Assert.Equal(written.Center.X, view.Center().X, 3);
                    Assert.Equal(written.Center.Y, view.Center().Y, 3);
                    Assert.True(session.Views.TryGet(1, out var restored));
                    Assert.Equal(written, restored);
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
    public void Split_panes_keep_a_page_view_written_by_the_other_pane()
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
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Views.TryGet(1, out _));
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = Assert.IsType<SurfacePageView>(Assert.IsType<Grid>(grid.Children[1]).Children[0]);
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && session.Views.TryGet(2, out _));
                    primary.ZoomIn();
                    primary.SetHand(true);
                    primary.Press(new Point(8, 6), 1);
                    primary.Move(new Point(28, 26));
                    primary.Release(new Point(28, 26));
                    Assert.True(session.Views.TryGet(1, out var written));
                    Assert.Equal(primary.Zoom(), written.Scale);
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "1" && session.Pages[1].IsRendered);
                    ViewerTestHost.Until(() => Math.Abs(second.Zoom() - written.Scale) < 0.001);
                    Assert.Equal(written.Scale, second.Zoom());
                    Assert.Equal(written.Center.X, second.Center().X, 3);
                    Assert.Equal(written.Center.Y, second.Center().Y, 3);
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
    public void Pan_or_zoom_leaves_the_other_pane_unchanged_when_both_show_the_same_page()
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
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Views.TryGet(1, out _));
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = Assert.IsType<SurfacePageView>(Assert.IsType<Grid>(grid.Children[1]).Children[0]);
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var otherZoom = second.Zoom();
                    var otherCenter = second.Center();
                    primary.ZoomIn();
                    primary.SetHand(true);
                    primary.Press(new Point(8, 6), 1);
                    primary.Move(new Point(28, 26));
                    primary.Release(new Point(28, 26));
                    Assert.True(session.Views.TryGet(1, out var written));
                    Assert.Equal(written.Scale, primary.Zoom());
                    Assert.Equal(written.Center.X, primary.Center().X, 3);
                    Assert.Equal(written.Center.Y, primary.Center().Y, 3);
                    Assert.Equal(otherZoom, second.Zoom());
                    Assert.Equal(otherCenter.X, second.Center().X, 3);
                    Assert.Equal(otherCenter.Y, second.Center().Y, 3);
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
    public void History_restore_applies_only_to_the_focused_pane_and_leaves_the_saved_view()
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
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Views.TryGet(1, out _));
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = Assert.IsType<SurfacePageView>(Assert.IsType<Grid>(grid.Children[1]).Children[0]);
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && session.Pages[1].IsRendered && second.Zoom() > 0);
                    var historicalZoom = second.Zoom();
                    var historicalCenter = second.Center();
                    var otherZoom = primary.Zoom();
                    var otherCenter = primary.Center();
                    second.ZoomIn();
                    Assert.True(session.Views.TryGet(1, out var saved));
                    Assert.Equal(otherZoom, primary.Zoom());
                    Assert.Equal(otherCenter.X, primary.Center().X, 3);
                    Assert.Equal(otherCenter.Y, primary.Center().Y, 3);
                    Assert.IsType<Button>(window.FindName("PreviousViewButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Math.Abs(second.Zoom() - historicalZoom) < 0.001);
                    Assert.Equal(historicalZoom, second.Zoom());
                    Assert.Equal(historicalCenter.X, second.Center().X, 3);
                    Assert.Equal(historicalCenter.Y, second.Center().Y, 3);
                    Assert.Equal(otherZoom, primary.Zoom());
                    Assert.Equal(otherCenter.X, primary.Center().X, 3);
                    Assert.Equal(otherCenter.Y, primary.Center().Y, 3);
                    Assert.True(session.Views.TryGet(1, out var after));
                    Assert.Equal(saved, after);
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
    public void Pan_or_zoom_leaves_the_other_pane_unchanged_when_pages_differ()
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
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Views.TryGet(1, out _));
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = Assert.IsType<SurfacePageView>(Assert.IsType<Grid>(grid.Children[1]).Children[0]);
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && session.Views.TryGet(2, out _));
                    var otherZoom = second.Zoom();
                    var otherCenter = second.Center();
                    primary.ZoomIn();
                    primary.SetHand(true);
                    primary.Press(new Point(8, 6), 1);
                    primary.Move(new Point(28, 26));
                    primary.Release(new Point(28, 26));
                    Assert.True(session.Views.TryGet(1, out var written));
                    Assert.Equal(written.Scale, primary.Zoom());
                    Assert.Equal(otherZoom, second.Zoom());
                    Assert.Equal(otherCenter.X, second.Center().X, 3);
                    Assert.Equal(otherCenter.Y, second.Center().Y, 3);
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
