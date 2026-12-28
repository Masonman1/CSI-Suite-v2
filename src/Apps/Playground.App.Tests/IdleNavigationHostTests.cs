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

public sealed class IdleNavigationHostTests
{
    [Fact]
    public void Next_and_previous_keep_idle_chrome_when_nothing_is_selected_or_edited()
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
                    RaiseEscape(window);
                    var idleTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ToolBackground"));
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var line = Assert.IsType<Button>(window.FindName("LineButton"));
                    var bar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, idleTool));
                    Assert.Equal(Visibility.Collapsed, bar.Visibility);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.False(session.Pages[1].IsEditing);

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.Same(idleTool, select.Background);
                    Assert.Same(idleTool, line.Background);
                    Assert.Equal(Visibility.Collapsed, bar.Visibility);
                    Assert.Null(session.Page(1).Selected);
                    Assert.False(session.Page(1).IsEditing);

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "3" && session.Pages.ContainsKey(3) && session.Pages[3].IsRendered);
                    Assert.Same(idleTool, select.Background);
                    Assert.Same(idleTool, line.Background);
                    Assert.Equal(Visibility.Collapsed, bar.Visibility);

                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages[2].IsRendered);
                    Assert.Same(idleTool, select.Background);
                    Assert.Same(idleTool, line.Background);
                    Assert.Equal(Visibility.Collapsed, bar.Visibility);

                    Assert.IsType<Button>(window.FindName("LastPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "3" && session.Pages[3].IsRendered);
                    Assert.Same(idleTool, select.Background);
                    Assert.Equal(Visibility.Collapsed, bar.Visibility);

                    Assert.IsType<Button>(window.FindName("FirstPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "1" && session.Pages[1].IsRendered);
                    Assert.Same(idleTool, select.Background);
                    Assert.Equal(Visibility.Collapsed, bar.Visibility);
                    Assert.Null(session.Pages[1].Selected);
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
    public void Next_page_still_exits_an_active_tool_and_clears_idle_selection()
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
                    var lineButton = Assert.IsType<Button>(window.FindName("LineButton"));
                    var bar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    var idleTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ToolBackground"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));

                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && bar.Visibility == Visibility.Visible);
                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = "9";
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, idleTool) && bar.Visibility == Visibility.Collapsed);

                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "1" && session.Pages[1].IsRendered);
                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && bar.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var markup = Assert.IsType<LineMarkup>(Assert.Single(session.Markup.Items));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, idleTool) && ReferenceEquals(session.Pages[1].Selected, markup));
                    Assert.Equal(Visibility.Visible, bar.Visibility);

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages[2].IsRendered);
                    Assert.Null(session.Page(1).Selected);
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Collapsed);
                    Assert.Same(idleTool, lineButton.Background);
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
