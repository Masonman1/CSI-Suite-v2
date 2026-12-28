using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class ModeButtonHostTests
{
    [Fact]
    public void Mode_buttons_show_lasting_view_states_independently()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 3);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Open(window, path);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && view.RenderSize.Height > 0 && view.Zoom() > 0);
                    Click(window, "OneFullPageButton");
                    AssertMode(window, continuous: false, fitted: true, vertical: false, horizontal: false);
                    AssertPlain(window, "NextPageButton");
                    AssertPlain(window, "UnsplitButton");
                    AssertActive(window, "NavSelectButton");

                    Click(window, "ScrollingPagesButton");
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Collapsed, 10000);
                    AssertMode(window, continuous: true, fitted: false, vertical: false, horizontal: false);

                    Click(window, "OneFullPageButton");
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Visible, 10000);
                    AssertMode(window, continuous: false, fitted: true, vertical: false, horizontal: false);

                    Click(window, "SplitVerticalButton");
                    window.UpdateLayout();
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && second.Zoom() > 0);
                    AssertBrush(window, "SplitVerticalButton", active: true);
                    AssertBrush(window, "SplitHorizontalButton", active: false);
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    AssertPlain(window, "UnsplitButton");
                    AssertActive(window, "NavSelectButton");

                    Click(window, "SplitHorizontalButton");
                    window.UpdateLayout();
                    AssertBrush(window, "SplitVerticalButton", active: false);
                    AssertBrush(window, "SplitHorizontalButton", active: true);

                    Click(window, "ScrollingPagesButton");
                    ViewerTestHost.Until(() => second.Visibility == Visibility.Collapsed, 10000);
                    AssertMode(window, continuous: true, fitted: false, vertical: false, horizontal: true);

                    Click(window, "OneFullPageButton");
                    ViewerTestHost.Until(() => second.Visibility == Visibility.Visible, 10000);
                    AssertMode(window, continuous: false, fitted: true, vertical: false, horizontal: true);

                    Click(window, "UnsplitButton");
                    window.UpdateLayout();
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Visible);
                    AssertBrush(window, "SplitVerticalButton", active: false);
                    AssertBrush(window, "SplitHorizontalButton", active: false);

                    Click(window, "OneFullPageButton");
                    AssertMode(window, continuous: false, fitted: true, vertical: false, horizontal: false);
                    view.ZoomIn();
                    AssertBrush(window, "OneFullPageButton", active: false);
                    AssertPlain(window, "NextPageButton");
                    AssertActive(window, "NavSelectButton");

                    Click(window, "OneFullPageButton");
                    AssertMode(window, continuous: false, fitted: true, vertical: false, horizontal: false);

                    var fitWidth = Assert.IsType<MenuItem>(window.FindName("FitWidth"));
                    fitWidth.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    ViewerTestHost.Until(() =>
                    {
                        var session = Assert.IsType<DocumentSession>(window.Session);
                        return Math.Abs(view.RenderSize.Width - (session.PageSize(1).Width * view.Zoom())) < 0.001;
                    });
                    if (!SameFit(window, view, 1))
                    {
                        AssertBrush(window, "OneFullPageButton", active: false);
                    }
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
    public void Activating_a_pane_updates_mode_buttons_from_that_pane_view()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 3);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Open(window, path);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && view.RenderSize.Height > 0 && view.Zoom() > 0);
                    Click(window, "OneFullPageButton");
                    AssertMode(window, continuous: false, fitted: true, vertical: false, horizontal: false);

                    Click(window, "ScrollingPagesButton");
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Collapsed, 10000);
                    AssertMode(window, continuous: true, fitted: false, vertical: false, horizontal: false);
                    AssertActive(window, "NavSelectButton");

                    Click(window, "SplitVerticalButton");
                    window.UpdateLayout();
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var primary = Assert.IsType<Grid>(window.FindName("PrimaryPane"));
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && second.Zoom() > 0);
                    Assert.Equal(Visibility.Visible, second.Visibility);
                    Assert.Equal(Visibility.Collapsed, view.Visibility);
                    var primaryScroll = PaneScroll(primary);
                    Assert.Equal(Visibility.Visible, primaryScroll.Visibility);
                    AssertMode(window, continuous: false, fitted: true, vertical: true, horizontal: false);
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    AssertActive(window, "NavSelectButton");

                    Activate(primaryScroll);
                    window.UpdateLayout();
                    Assert.Equal(Visibility.Collapsed, view.Visibility);
                    Assert.Equal(Visibility.Visible, primaryScroll.Visibility);
                    AssertMode(window, continuous: true, fitted: false, vertical: true, horizontal: false);
                    AssertActive(window, "NavSelectButton");

                    Activate(second);
                    window.UpdateLayout();
                    Assert.Equal(Visibility.Visible, second.Visibility);
                    AssertMode(window, continuous: false, fitted: true, vertical: true, horizontal: false);
                    AssertActive(window, "NavSelectButton");

                    second.ZoomIn();
                    AssertBrush(window, "OneFullPageButton", active: false);
                    AssertMode(window, continuous: false, fitted: false, vertical: true, horizontal: false);

                    Activate(primaryScroll);
                    window.UpdateLayout();
                    AssertMode(window, continuous: true, fitted: false, vertical: true, horizontal: false);

                    Activate(second);
                    window.UpdateLayout();
                    AssertMode(window, continuous: false, fitted: false, vertical: true, horizontal: false);

                    Click(window, "OneFullPageButton");
                    AssertMode(window, continuous: false, fitted: true, vertical: true, horizontal: false);

                    Activate(primaryScroll);
                    window.UpdateLayout();
                    Assert.Equal(Visibility.Visible, primaryScroll.Visibility);
                    AssertMode(window, continuous: true, fitted: false, vertical: true, horizontal: false);
                    AssertActive(window, "NavSelectButton");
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

    private static void AssertMode(SurfaceHostWindow window, bool continuous, bool fitted, bool vertical, bool horizontal)
    {
        AssertBrush(window, "ScrollingPagesButton", continuous);
        AssertBrush(window, "OneFullPageButton", fitted);
        AssertBrush(window, "SplitVerticalButton", vertical);
        AssertBrush(window, "SplitHorizontalButton", horizontal);
    }

    private static void AssertBrush(SurfaceHostWindow window, string name, bool active)
    {
        var button = Assert.IsType<Button>(window.FindName(name));
        var expected = Assert.IsType<SolidColorBrush>(window.FindResource(active ? "App.ActiveTool" : "App.ToolBackground"));
        ViewerTestHost.Until(() => ReferenceEquals(button.Background, expected));
        Assert.Same(expected, button.Background);
    }

    private static void AssertPlain(SurfaceHostWindow window, string name)
    {
        AssertBrush(window, name, active: false);
    }

    private static void AssertActive(SurfaceHostWindow window, string name)
    {
        AssertBrush(window, name, active: true);
    }

    private static void Click(SurfaceHostWindow window, string name)
    {
        Assert.IsType<Button>(window.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static void Activate(UIElement target)
    {
        var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseDownEvent
        };
        target.RaiseEvent(down);
    }

    private static ScrollViewer PaneScroll(Grid pane)
    {
        foreach (UIElement child in pane.Children)
        {
            if (child is ScrollViewer scroll)
            {
                return scroll;
            }
        }

        throw new InvalidOperationException("The pane has no continuous scroll viewer.");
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

    private static void Open(SurfaceHostWindow window, string path)
    {
        var opening = window.OpenDocumentAsync(path);
        ViewerTestHost.Until(() => opening.IsCompleted, 10000);
        opening.GetAwaiter().GetResult();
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
}
