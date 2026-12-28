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

public sealed class PropertyChangeHostTests
{
    [Fact]
    public void Property_bar_value_change_keeps_the_attached_tool_and_the_displayed_value()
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

                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var bar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
                    ViewerTestHost.Until(() => session.Pages[1].Tool is RectangleTool && session.Pages[2].Tool is RectangleTool);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Null(session.Pages[2].Selected);
                    Assert.False(session.Pages[1].IsEditing);
                    Assert.False(session.Pages[2].IsEditing);

                    var firstTool = session.Pages[1].Tool;
                    var secondTool = session.Pages[2].Tool;
                    var firstChanges = 0;
                    var secondChanges = 0;
                    session.Pages[1].ToolChanged += (_, _) => firstChanges++;
                    session.Pages[2].ToolChanged += (_, _) => secondChanges++;

                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = InvariantNumber.Text(6);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() =>
                    {
                        try
                        {
                            return File.Exists(settings)
                                && File.ReadAllText(settings).Contains("\"Surface.Rectangle.Thickness\":\"" + InvariantNumber.Text(6) + "\"", StringComparison.Ordinal);
                        }
                        catch (IOException)
                        {
                            return false;
                        }
                    });

                    Assert.Equal(0, firstChanges);
                    Assert.Equal(0, secondChanges);
                    Assert.Same(firstTool, session.Pages[1].Tool);
                    Assert.Same(secondTool, session.Pages[2].Tool);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    Assert.Equal(InvariantNumber.Text(6), thickness.Text);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Null(session.Pages[2].Selected);

                    primary.Press(ViewPoint(primary, new Point(40, 40)), 1);
                    primary.Release(ViewPoint(primary, new Point(40, 40)));
                    Assert.True(session.Pages[1].Pending);
                    primary.Move(ViewPoint(primary, new Point(90, 80)));
                    primary.Press(ViewPoint(primary, new Point(160, 140)), 1);
                    primary.Release(ViewPoint(primary, new Point(160, 140)));
                    var drawn = Assert.IsType<RectangleMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Equal(6, drawn.Thickness);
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
    public void Selected_markup_property_change_still_updates_the_markup()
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
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var bar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);

                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var drawn = Assert.IsType<RectangleMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    ViewerTestHost.Until(() => ReferenceEquals(session.Pages[1].Selected, drawn) && bar.Visibility == Visibility.Visible);

                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = InvariantNumber.Text(8);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => drawn.Thickness == 8);
                    Assert.Equal(8, drawn.Thickness);
                    Assert.Equal(InvariantNumber.Text(8), thickness.Text);
                    Assert.Same(drawn, session.Pages[1].Selected);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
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
