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
    public void Startup_apply_view_fits_the_page_and_writes_pane_state()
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
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && view.RenderSize.Height > 0 && session.Pages[1].IsRendered && view.Zoom() > 0);
                    AssertFitted(view, session, 1);
                    var size = session.PageSize(1);
                    Assert.Equal(size.Width / 2, view.Center().X, 3);
                    Assert.Equal(size.Height / 2, view.Center().Y, 3);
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
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered && view.Zoom() > 0);
                    view.ZoomIn();
                    view.SetHand(true);
                    view.Press(new Point(8, 6), 1);
                    view.Move(new Point(28, 26));
                    view.Release(new Point(28, 26));
                    var writtenScale = view.Zoom();
                    var writtenCenter = view.Center();
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && Math.Abs(view.Center().X - session.PageSize(2).Width / 2) < 1);
                    AssertFitted(view, session, 2);
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "1" && session.Pages[1].IsRendered);
                    ViewerTestHost.Until(() => Math.Abs(view.Zoom() - writtenScale) < 0.001);
                    Assert.Equal(writtenScale, view.Zoom());
                    Assert.Equal(writtenCenter.X, view.Center().X, 3);
                    Assert.Equal(writtenCenter.Y, view.Center().Y, 3);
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
    public void Split_panes_restore_each_pane_own_page_view()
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
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered && primary.Zoom() > 0);
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && session.Pages[1].IsRendered && second.Zoom() > 0);
                    var secondScale = second.Zoom();
                    var secondCenter = second.Center();
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && Math.Abs(second.Center().X - session.PageSize(2).Width / 2) < 1);
                    primary.ZoomIn();
                    primary.SetHand(true);
                    primary.Press(new Point(8, 6), 1);
                    primary.Move(new Point(28, 26));
                    primary.Release(new Point(28, 26));
                    var primaryScale = primary.Zoom();
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered && Math.Abs(second.Zoom() - secondScale) < 0.001);
                    Assert.Equal(secondScale, second.Zoom());
                    Assert.Equal(secondCenter.X, second.Center().X, 3);
                    Assert.Equal(secondCenter.Y, second.Center().Y, 3);
                    Assert.Equal(primaryScale, primary.Zoom());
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
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered && primary.Zoom() > 0);
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && session.Pages[1].IsRendered && second.Zoom() > 0);
                    var otherZoom = second.Zoom();
                    var otherCenter = second.Center();
                    primary.ZoomIn();
                    primary.SetHand(true);
                    primary.Press(new Point(8, 6), 1);
                    primary.Move(new Point(28, 26));
                    primary.Release(new Point(28, 26));
                    Assert.NotEqual(otherZoom, primary.Zoom());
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
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered && primary.Zoom() > 0);
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && session.Pages[1].IsRendered && second.Zoom() > 0);
                    var historicalZoom = second.Zoom();
                    var historicalCenter = second.Center();
                    var otherZoom = primary.Zoom();
                    var otherCenter = primary.Center();
                    second.ZoomIn();
                    var savedZoom = second.Zoom();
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
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && Math.Abs(second.Center().X - session.PageSize(2).Width / 2) < 1);
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Math.Abs(second.Zoom() - savedZoom) < 0.001);
                    Assert.Equal(savedZoom, second.Zoom());
                    Assert.Equal(otherZoom, primary.Zoom());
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
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered && primary.Zoom() > 0);
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && session.Pages[1].IsRendered && second.Zoom() > 0);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && Math.Abs(second.Center().X - session.PageSize(2).Width / 2) < 1);
                    var otherZoom = second.Zoom();
                    var otherCenter = second.Center();
                    primary.ZoomIn();
                    primary.SetHand(true);
                    primary.Press(new Point(8, 6), 1);
                    primary.Move(new Point(28, 26));
                    primary.Release(new Point(28, 26));
                    Assert.NotEqual(otherZoom, primary.Zoom());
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
    public void Restart_restores_the_primary_pane_page_zoom_and_center()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            double savedZoom = 0;
            Point savedCenter = default;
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
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered && view.Zoom() > 0);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2");
                    view.ZoomIn();
                    view.SetHand(true);
                    view.Press(new Point(8, 6), 1);
                    view.Move(new Point(28, 26));
                    view.Release(new Point(28, 26));
                    savedZoom = view.Zoom();
                    savedCenter = view.Center();
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }

                var restored = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    restored.Show();
                    var select = Assert.IsType<Button>(restored.FindName("NavSelectButton"));
                    var active = Assert.IsType<SolidColorBrush>(restored.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
                    var opening = restored.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(restored.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(restored.Session);
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(restored.FindName("PageField")).Text == "2" && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    ViewerTestHost.Until(() => Math.Abs(view.Zoom() - savedZoom) < 0.001);
                    Assert.Equal(savedZoom, view.Zoom());
                    Assert.Equal(savedCenter.X, view.Center().X, 3);
                    Assert.Equal(savedCenter.Y, view.Center().Y, 3);
                }
                finally
                {
                    restored.Close();
                    ViewerTestHost.Await(restored.PlacementSaved);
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
    public void Rebinding_a_pane_loads_that_session_view_or_the_default()
    {
        var settings = TempFiles.NewPath();
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(first);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Other", 72, 520, "Helvetica", 12))
                .Save(second);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
                    var opening = window.OpenDocumentAsync(first);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && firstSession.Pages[1].IsRendered && view.Zoom() > 0);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => firstSession.Pages.ContainsKey(2) && firstSession.Pages[2].IsRendered && Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2");
                    view.ZoomIn();
                    var savedZoom = view.Zoom();
                    var savedCenter = view.Center();
                    var openingSecond = window.OpenDocumentAsync(second);
                    ViewerTestHost.Until(() => openingSecond.IsCompleted, 10000);
                    openingSecond.GetAwaiter().GetResult();
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    Assert.NotSame(firstSession, secondSession);
                    ViewerTestHost.Until(() => secondSession.Pages[1].IsRendered && Assert.IsType<TextBox>(window.FindName("PageField")).Text == "1");
                    AssertFitted(view, secondSession, 1);
                    var strip = Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane")));
                    ClickTab(strip, 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession) && Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2");
                    ViewerTestHost.Until(() => Math.Abs(view.Zoom() - savedZoom) < 0.001);
                    Assert.Equal(savedZoom, view.Zoom());
                    Assert.Equal(savedCenter.X, view.Center().X, 3);
                    Assert.Equal(savedCenter.Y, view.Center().Y, 3);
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
            if (File.Exists(first))
            {
                File.Delete(first);
            }

            if (File.Exists(second))
            {
                File.Delete(second);
            }
        }
    }

    private static TabControl Strip(Grid pane)
    {
        foreach (UIElement child in pane.Children)
        {
            if (child is TabControl tabs)
            {
                return tabs;
            }
        }

        throw new InvalidOperationException("The pane has no tab strip.");
    }

    private static void ClickTab(TabControl tabs, int index)
    {
        tabs.SelectedIndex = index;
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
