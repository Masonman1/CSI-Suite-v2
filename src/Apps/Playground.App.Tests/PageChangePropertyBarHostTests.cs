using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class PageChangePropertyBarHostTests
{
    [Fact]
    public void Next_and_previous_page_update_chrome_and_refresh_the_property_bar_when_the_tool_exits()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 3);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var bar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
                    Assert.False(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Collapsed);
                    Assert.Equal(Visibility.Collapsed, bar.Visibility);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    AssertBrush(window, "LineButton", active: false);

                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = "9";
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "3" && session.Pages.ContainsKey(3) && session.Pages[3].IsRendered);
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Collapsed);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);

                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
                    thickness.Text = "9";
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages[2].IsRendered);
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Collapsed);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    AssertBrush(window, "LineButton", active: false);
                }
                finally
                {
                    Close(window);
                }
            });
        }
        finally
        {
            Cleanup(settings, path);
        }
    }

    [Fact]
    public void Fit_width_and_one_full_page_keep_the_property_bar_and_update_mode_chrome()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 2);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && view.RenderSize.Height > 0 && session.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var bar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = "9";
                    view.ZoomIn();
                    AssertBrush(window, "OneFullPageButton", active: false);

                    Assert.IsType<MenuItem>(window.FindName("FitWidth")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    ViewerTestHost.Until(() => Math.Abs(view.RenderSize.Width - (session.PageSize(1).Width * view.Zoom())) < 0.001);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("9", thickness.Text);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);

                    view.ZoomIn();
                    AssertBrush(window, "OneFullPageButton", active: false);
                    Assert.IsType<Button>(window.FindName("OneFullPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => SameFit(window, view, 1));
                    AssertBrush(window, "OneFullPageButton", active: true);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("9", thickness.Text);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    Assert.True(Assert.IsType<MenuItem>(window.FindName("FitWidth")).IsEnabled);
                }
                finally
                {
                    Close(window);
                }
            });
        }
        finally
        {
            Cleanup(settings, path);
        }
    }

    [Fact]
    public void Continuous_anchor_page_changes_keep_the_property_bar_and_update_the_page_field()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 3);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var pane = Assert.IsType<Grid>(window.FindName("PrimaryPane"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var bar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = "9";

                    Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => TryPaneScroll(pane) is ScrollViewer found && found.Visibility == Visibility.Visible && view.Visibility == Visibility.Collapsed, 10000);
                    AssertBrush(window, "ScrollingPagesButton", active: true);
                    Assert.Equal("9", thickness.Text);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    var scroll = PaneScroll(pane);
                    ViewerTestHost.Until(() => scroll.ScrollableHeight > 0, 10000);

                    scroll.ScrollToVerticalOffset(scroll.ScrollableHeight / 2);
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2", 10000);
                    Assert.Equal("9", thickness.Text);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);

                    scroll.ScrollToVerticalOffset(scroll.ScrollableHeight);
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "3", 10000);
                    Assert.Equal("9", thickness.Text);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);

                    Assert.IsType<Button>(window.FindName("OneFullPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Visible && TryPaneScroll(pane) is null, 10000);
                    AssertBrush(window, "OneFullPageButton", active: true);
                    Assert.Equal("3", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("9", thickness.Text);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                }
                finally
                {
                    Close(window);
                }
            });
        }
        finally
        {
            Cleanup(settings, path);
        }
    }

    [Fact]
    public void Changing_the_active_tool_or_selection_still_refreshes_the_property_bar()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 2);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var bar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = "9";

                    Assert.IsType<Button>(window.FindName("ArrowButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible
                        && Assert.IsType<StackPanel>(bar.FindName("ArrowSizeGroup")).Visibility == Visibility.Visible);
                    Assert.NotEqual("9", thickness.Text);

                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible
                        && Assert.IsType<StackPanel>(bar.FindName("ArrowSizeGroup")).Visibility == Visibility.Collapsed);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var line = Assert.IsType<LineMarkup>(Assert.Single(session.Markup.Items));
                    ViewerTestHost.Until(() => ReferenceEquals(session.Pages[1].Selected, line));

                    Assert.IsType<Button>(window.FindName("NavSelectButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Collapsed);
                    view.Press(ViewPoint(view, new Point(100, 90)), 1);
                    view.Release(ViewPoint(view, new Point(100, 90)));
                    ViewerTestHost.Until(() => ReferenceEquals(session.Pages[1].Selected, line) && bar.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(8, 8)), 1);
                    view.Release(ViewPoint(view, new Point(8, 8)));
                    ViewerTestHost.Until(() => session.Pages[1].Selected is null && bar.Visibility == Visibility.Collapsed);
                    Assert.Equal(Visibility.Collapsed, bar.Visibility);
                    view.Press(ViewPoint(view, new Point(100, 90)), 1);
                    view.Release(ViewPoint(view, new Point(100, 90)));
                    ViewerTestHost.Until(() => ReferenceEquals(session.Pages[1].Selected, line) && bar.Visibility == Visibility.Visible);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                }
                finally
                {
                    Close(window);
                }
            });
        }
        finally
        {
            Cleanup(settings, path);
        }
    }

    private static SurfaceHostWindow OpenHost(string settings, string path)
    {
        var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
        window.Show();
        WaitForSelect(window);
        Open(window, path);
        return window;
    }

    private static void Open(SurfaceHostWindow window, string path)
    {
        var opening = window.OpenDocumentAsync(path);
        ViewerTestHost.Until(() => opening.IsCompleted, 10000);
        opening.GetAwaiter().GetResult();
    }

    private static void Close(SurfaceHostWindow window)
    {
        window.Close();
        ViewerTestHost.Await(window.PlacementSaved);
    }

    private static Point ViewPoint(SurfacePageView view, Point page)
    {
        var camera = view.Camera();
        return new Point((page.X * camera.Zoom) + camera.PanX, (page.Y * camera.Zoom) + camera.PanY);
    }

    private static ScrollViewer PaneScroll(Grid pane)
    {
        return TryPaneScroll(pane) ?? throw new InvalidOperationException("The pane has no continuous scroll viewer.");
    }

    private static ScrollViewer? TryPaneScroll(Grid pane)
    {
        foreach (UIElement child in pane.Children)
        {
            if (child is ScrollViewer scroll)
            {
                return scroll;
            }
        }

        return null;
    }

    private static bool SameFit(SurfaceHostWindow window, SurfacePageView view, int page)
    {
        if (window.Session is not DocumentSession session)
        {
            return false;
        }

        var size = session.PageSize(page);
        var zoom = view.Zoom();
        var fittedWidth = zoom * size.Width;
        var fittedHeight = zoom * size.Height;
        return fittedWidth <= view.RenderSize.Width + 1
            && fittedHeight <= view.RenderSize.Height + 1
            && (Math.Abs(fittedWidth - view.RenderSize.Width) < 1.5
                || Math.Abs(fittedHeight - view.RenderSize.Height) < 1.5);
    }

    private static void AssertBrush(SurfaceHostWindow window, string name, bool active)
    {
        var button = Assert.IsType<Button>(window.FindName(name));
        var expected = Assert.IsType<SolidColorBrush>(window.FindResource(active ? "App.ActiveTool" : "App.ToolBackground"));
        ViewerTestHost.Until(() => ReferenceEquals(button.Background, expected));
        Assert.Same(expected, button.Background);
    }

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }

    private static void Write(string path, int pages)
    {
        var builder = PdfDocumentBuilder.Create();
        for (var page = 0; page < pages; page++)
        {
            builder.AddPage(item => item.AddText((page + 1).ToString(), 72, 520, "Helvetica", 12));
        }

        builder.Save(path);
    }

    private static void Cleanup(string settings, string path)
    {
        TempFiles.Delete(settings);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
