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

public sealed class CursorHostTests
{
    [Fact]
    public void Host_applies_each_tool_cursor_and_gives_zoom_its_own()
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
                    WaitForActive(window, "NavSelectButton");
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.Same(Cursors.Arrow, view.Cursor);

                    Click(window, "PanButton");
                    WaitForActive(window, "PanButton");
                    Assert.Same(Cursors.Hand, view.Cursor);

                    Click(window, "SelectTextButton");
                    WaitForActive(window, "SelectTextButton");
                    Assert.Same(Cursors.IBeam, view.Cursor);

                    Click(window, "ZoomToolButton");
                    WaitForActive(window, "ZoomToolButton");
                    Assert.Same(ZoomTool.Matching(ModifierKeys.None), view.Cursor);
                    Assert.NotSame(Cursors.Cross, view.Cursor);

                    Click(window, "RectangleButton");
                    WaitForActive(window, "RectangleButton");
                    Assert.Same(Cursors.Cross, view.Cursor);

                    Click(window, "LineButton");
                    WaitForActive(window, "LineButton");
                    Assert.Same(Cursors.Cross, view.Cursor);

                    Click(window, "HighlightButton");
                    WaitForActive(window, "HighlightButton");
                    Assert.Same(Cursors.Cross, view.Cursor);

                    Click(window, "NavSelectButton");
                    WaitForActive(window, "NavSelectButton");
                    Assert.Same(Cursors.Arrow, view.Cursor);

                    var rectCloudBar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    Click(window, "RectangleButton");
                    WaitForActive(window, "RectangleButton");
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Visible);
                    Click(window, "SelectTextButton");
                    WaitForActive(window, "SelectTextButton");
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Collapsed);
                    Assert.Equal(Visibility.Collapsed, rectCloudBar.Visibility);

                    Click(window, "RectangleButton");
                    WaitForActive(window, "RectangleButton");
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Visible);
                    Click(window, "ZoomToolButton");
                    WaitForActive(window, "ZoomToolButton");
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Collapsed);
                    Assert.Equal(Visibility.Collapsed, rectCloudBar.Visibility);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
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

    private static void Click(SurfaceHostWindow window, string name)
    {
        Assert.IsType<Button>(window.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static void WaitForActive(SurfaceHostWindow window, string name)
    {
        var button = Assert.IsType<Button>(window.FindName(name));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(button.Background, active));
    }
}
