using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class SurfaceHostTests
{
    [Fact]
    public void Surface_host_shows_color_and_thickness()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path));
                try
                {
                    Assert.Equal("Surface", window.Title);
                    Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    Assert.Equal("Rectangle", Assert.IsType<Button>(window.FindName("RectangleButton")).Content);
                    Assert.Equal("Line", Assert.IsType<Button>(window.FindName("LineButton")).Content);
                    var color = Assert.IsType<Button>(window.FindName("ColorButton"));
                    var thickness = Assert.IsType<TextBox>(window.FindName("ThicknessBox"));
                    var stroke = Assert.IsType<StackPanel>(window.FindName("StrokeProperties"));
                    window.Show();
                    ViewerTestHost.Until(() => thickness.Text == InvariantNumber.Text(3));
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    var brush = Assert.IsType<SolidColorBrush>(color.Background);
                    Assert.Equal(Colors.Red, brush.Color);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }
}
