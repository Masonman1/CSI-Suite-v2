using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer.Tests;
using Xunit;

namespace PdfViewer.App.Tests;

public sealed class MainWindowSurfaceTests
{
    [Fact]
    public void Main_window_hosts_the_surface_and_not_the_old_control()
    {
        var path = TempFiles.File("ui.json");
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = App.CreateMainWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    Assert.Equal("PDF Viewer", window.Title);
                    Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    Assert.Null(window.FindName("Viewer"));
                    Assert.Equal("Save", Assert.IsType<MenuItem>(window.FindName("SaveButton")).Header);
                    Assert.Equal("Rectangle", Assert.IsType<Button>(window.FindName("RectangleButton")).Content);
                    Assert.Equal("Line", Assert.IsType<Button>(window.FindName("LineButton")).Content);
                    Assert.Equal("Arrow", Assert.IsType<Button>(window.FindName("ArrowButton")).Content);
                    Assert.Equal("Cloud", Assert.IsType<Button>(window.FindName("CloudButton")).Content);
                    Assert.Equal("Highlight", Assert.IsType<Button>(window.FindName("HighlightButton")).Content);
                    Assert.Equal("Strike-through", Assert.IsType<Button>(window.FindName("StrikeThroughButton")).Content);
                    Assert.Equal("Text box", Assert.IsType<Button>(window.FindName("TextButton")).Content);
                    Assert.Equal("Typewriter", Assert.IsType<Button>(window.FindName("TypewriterButton")).Content);
                    Assert.Equal("Callout", Assert.IsType<Button>(window.FindName("CalloutButton")).Content);
                    Assert.Equal("Stamp", Assert.IsType<Button>(window.FindName("StampButton")).Content);
                    Assert.Null(window.FindName("ImportStampButton"));
                    window.ReportAfterTools("placement");
                    window.Show();
                    var thickness = Assert.IsType<TextBox>(window.FindName("ThicknessBox"));
                    var fault = Assert.IsType<TextBlock>(window.FindName("Fault"));
                    ViewerTestHost.Until(() => thickness.Text == InvariantNumber.Text(3) && fault.Text == "placement");
                    Assert.Equal(Visibility.Visible, Assert.IsType<StackPanel>(window.FindName("StrokeProperties")).Visibility);
                    var brush = Assert.IsType<SolidColorBrush>(Assert.IsType<Button>(window.FindName("ColorButton")).Background);
                    Assert.Equal(Colors.Red, brush.Color);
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
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Main_window_moves_between_pages_and_saves()
    {
        var settings = TempFiles.File("ui.json");
        var path = TempFiles.File("pages.pdf");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = App.CreateMainWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    var previous = Assert.IsType<Button>(window.FindName("PreviousPageButton"));
                    var next = Assert.IsType<Button>(window.FindName("NextPageButton"));
                    var save = Assert.IsType<MenuItem>(window.FindName("SaveButton"));
                    var field = Assert.IsType<TextBox>(window.FindName("PageField"));
                    var label = Assert.IsType<TextBlock>(window.FindName("PageLabel"));
                    Assert.False(previous.IsEnabled);
                    Assert.False(next.IsEnabled);
                    Assert.False(save.IsEnabled);
                    window.Show();
                    var thickness = Assert.IsType<TextBox>(window.FindName("ThicknessBox"));
                    ViewerTestHost.Until(() => thickness.Text == InvariantNumber.Text(3));
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    Assert.Equal("1", field.Text);
                    Assert.Equal("/ 2", label.Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    Assert.False(previous.IsEnabled);
                    Assert.True(next.IsEnabled);
                    next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", field.Text);
                    Assert.Equal("/ 2", label.Text);
                    Assert.True(previous.IsEnabled);
                    Assert.False(next.IsEnabled);
                    var source = PresentationSource.FromVisual(window);
                    Assert.NotNull(source);
                    var up = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.PageUp)
                    {
                        RoutedEvent = Keyboard.PreviewKeyDownEvent
                    };
                    window.RaiseEvent(up);
                    Assert.Equal("1", field.Text);
                    Assert.Equal("/ 2", label.Text);
                    save.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    Assert.True(save.IsEnabled);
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
            TempFiles.Delete(path);
        }
    }
}
