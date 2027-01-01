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
    public void Mode_buttons_show_one_lasting_view_mode()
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
                    AssertOneMode(window, "SinglePageButton");
                    AssertPlain(window, "NextPageButton");
                    AssertActive(window, "NavSelectButton");

                    Click(window, "ScrollingPagesButton");
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Collapsed, 10000);
                    AssertOneMode(window, "ScrollingPagesButton");

                    Click(window, "SinglePageButton");
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Visible, 10000);
                    AssertOneMode(window, "SinglePageButton");

                    Click(window, "SplitVerticalButton");
                    window.UpdateLayout();
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && second.Zoom() > 0);
                    AssertOneMode(window, "SplitVerticalButton");
                    AssertActive(window, "NavSelectButton");

                    Click(window, "SplitHorizontalButton");
                    window.UpdateLayout();
                    AssertOneMode(window, "SplitHorizontalButton");

                    Click(window, "ScrollingPagesButton");
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Collapsed, 10000);
                    AssertOneMode(window, "ScrollingPagesButton");
                    Assert.Single(grid.Children);

                    Click(window, "SinglePageButton");
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Visible, 10000);
                    AssertOneMode(window, "SinglePageButton");

                    view.ZoomIn();
                    AssertPlain(window, "OneFullPageButton");
                    AssertOneMode(window, "SinglePageButton");
                    AssertPlain(window, "NextPageButton");
                    AssertActive(window, "NavSelectButton");

                    Click(window, "OneFullPageButton");
                    AssertPlain(window, "OneFullPageButton");
                    AssertOneMode(window, "SinglePageButton");

                    var fitWidth = Assert.IsType<MenuItem>(window.FindName("FitWidth"));
                    fitWidth.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    ViewerTestHost.Until(() =>
                    {
                        var session = Assert.IsType<DocumentSession>(window.Session);
                        return Math.Abs(view.RenderSize.Width - (session.PageSize(1).Width * view.Zoom())) < 0.001;
                    });
                    AssertPlain(window, "OneFullPageButton");
                    AssertOneMode(window, "SinglePageButton");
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
    public void Activating_a_pane_keeps_the_lasting_split_mode()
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
                    AssertOneMode(window, "SinglePageButton");

                    Click(window, "SplitVerticalButton");
                    window.UpdateLayout();
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var primary = Assert.IsType<Grid>(window.FindName("PrimaryPane"));
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    ViewerTestHost.Until(() => second.RenderSize.Width > 0 && second.Zoom() > 0);
                    Assert.Equal(Visibility.Visible, second.Visibility);
                    AssertOneMode(window, "SplitVerticalButton");
                    AssertActive(window, "NavSelectButton");

                    Activate(view);
                    window.UpdateLayout();
                    AssertOneMode(window, "SplitVerticalButton");
                    AssertActive(window, "NavSelectButton");

                    Activate(second);
                    window.UpdateLayout();
                    Assert.Equal(Visibility.Visible, second.Visibility);
                    AssertOneMode(window, "SplitVerticalButton");
                    AssertActive(window, "NavSelectButton");

                    second.ZoomIn();
                    AssertPlain(window, "OneFullPageButton");
                    AssertOneMode(window, "SplitVerticalButton");

                    Activate(view);
                    window.UpdateLayout();
                    AssertOneMode(window, "SplitVerticalButton");

                    Activate(second);
                    window.UpdateLayout();
                    AssertOneMode(window, "SplitVerticalButton");
                    Assert.Same(primary, view.Parent);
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

    private static void AssertOneMode(SurfaceHostWindow window, string selected)
    {
        AssertBrush(window, "SinglePageButton", selected == "SinglePageButton");
        AssertBrush(window, "SplitHorizontalButton", selected == "SplitHorizontalButton");
        AssertBrush(window, "SplitVerticalButton", selected == "SplitVerticalButton");
        AssertBrush(window, "ScrollingPagesButton", selected == "ScrollingPagesButton");
        AssertPlain(window, "OneFullPageButton");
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
