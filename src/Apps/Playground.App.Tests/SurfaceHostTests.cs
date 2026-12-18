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
                    Assert.Equal("Text box", Assert.IsType<Button>(window.FindName("TextButton")).Content);
                    Assert.Equal("Typewriter", Assert.IsType<Button>(window.FindName("TypewriterButton")).Content);
                    Assert.Equal("Callout", Assert.IsType<Button>(window.FindName("CalloutButton")).Content);
                    var color = Assert.IsType<Button>(window.FindName("ColorButton"));
                    var thickness = Assert.IsType<TextBox>(window.FindName("ThicknessBox"));
                    var stroke = Assert.IsType<StackPanel>(window.FindName("StrokeProperties"));
                    window.Show();
                    ViewerTestHost.Until(() => thickness.Text == InvariantNumber.Text(3));
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<StackPanel>(window.FindName("TextProperties")).Visibility);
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

    [Fact]
    public void Surface_host_text_tool_shows_font_size_and_color()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path));
                try
                {
                    window.Show();
                    var thickness = Assert.IsType<TextBox>(window.FindName("ThicknessBox"));
                    ViewerTestHost.Until(() => thickness.Text == InvariantNumber.Text(3));
                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var fontSize = Assert.IsType<TextBox>(window.FindName("FontSizeBox"));
                    ViewerTestHost.Until(() => fontSize.Text == InvariantNumber.Text(12));
                    Assert.Equal(Visibility.Visible, Assert.IsType<StackPanel>(window.FindName("TextProperties")).Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<StackPanel>(window.FindName("StrokeProperties")).Visibility);
                    var swatch = Assert.IsType<SolidColorBrush>(Assert.IsType<Button>(window.FindName("TextColorButton")).Background);
                    Assert.Equal(Colors.Black, swatch.Color);
                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => fontSize.Text == InvariantNumber.Text(12));
                    Assert.Equal(Visibility.Visible, Assert.IsType<StackPanel>(window.FindName("TextProperties")).Visibility);
                    Assert.IsType<Button>(window.FindName("CalloutButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => fontSize.Text == InvariantNumber.Text(12));
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<StackPanel>(window.FindName("StrokeProperties")).Visibility);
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
