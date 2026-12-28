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

public sealed class ActiveToolButtonHostTests
{
    [Fact]
    public void Clicking_the_already_active_tool_keeps_the_tool_attached_on_both_panes()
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
                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && second.RenderSize.Width > 0);

                    var rectangle = Assert.IsType<Button>(window.FindName("RectangleButton"));
                    var bar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    rectangle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(rectangle.Background, activeTool) && bar.Visibility == Visibility.Visible);
                    ViewerTestHost.Until(() => session.Pages[1].Tool is RectangleTool && session.Pages[2].Tool is RectangleTool);
                    var firstTool = session.Pages[1].Tool;
                    var secondTool = session.Pages[2].Tool;
                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = "9";
                    Assert.Equal(Cursors.Cross, primary.Cursor);
                    Assert.Equal(Cursors.Cross, second.Cursor);

                    rectangle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Same(activeTool, rectangle.Background);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    Assert.Equal("9", thickness.Text);
                    Assert.Same(firstTool, session.Pages[1].Tool);
                    Assert.Same(secondTool, session.Pages[2].Tool);
                    Assert.Equal(Cursors.Cross, primary.Cursor);
                    Assert.Equal(Cursors.Cross, second.Cursor);

                    primary.Press(ViewPoint(primary, new Point(40, 40)), 1);
                    primary.Release(ViewPoint(primary, new Point(40, 40)));
                    Assert.True(session.Pages[1].Pending);
                    RaiseEscape(window);
                    Assert.False(session.Pages[1].Pending);

                    var line = Assert.IsType<Button>(window.FindName("LineButton"));
                    var stroke = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    line.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(line.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    Assert.IsType<LineTool>(session.Pages[1].Tool);
                    Assert.IsType<LineTool>(session.Pages[2].Tool);
                    Assert.NotSame(firstTool, session.Pages[1].Tool);
                    Assert.NotSame(secondTool, session.Pages[2].Tool);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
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
    public void Clicking_the_already_active_select_tool_keeps_select_interaction()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 1);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, activeTool) && session.Pages[1].Tool is SurfacePointerTool);
                    var tool = session.Pages[1].Tool;
                    Assert.Same(Cursors.Arrow, view.Cursor);

                    select.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Same(activeTool, select.Background);
                    Assert.Same(tool, session.Pages[1].Tool);
                    Assert.Same(Cursors.Arrow, view.Cursor);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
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

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }

    private static void RaiseEscape(Window window)
    {
        var source = PresentationSource.FromVisual(window);
        Assert.NotNull(source);
        var args = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, source, 0, System.Windows.Input.Key.Escape)
        {
            RoutedEvent = System.Windows.Input.Keyboard.PreviewKeyDownEvent
        };
        window.RaiseEvent(args);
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
