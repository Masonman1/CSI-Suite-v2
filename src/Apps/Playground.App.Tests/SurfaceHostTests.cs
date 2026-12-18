using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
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
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement());
                try
                {
                    Assert.Equal("Playground", window.Title);
                    Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    Assert.Equal("Rectangle", Assert.IsType<Button>(window.FindName("RectangleButton")).Content);
                    Assert.Equal("Line", Assert.IsType<Button>(window.FindName("LineButton")).Content);
                    Assert.Equal("Highlight", Assert.IsType<Button>(window.FindName("HighlightButton")).Content);
                    Assert.Equal("Text box", Assert.IsType<Button>(window.FindName("TextButton")).Content);
                    Assert.Equal("Typewriter", Assert.IsType<Button>(window.FindName("TypewriterButton")).Content);
                    Assert.Equal("Callout", Assert.IsType<Button>(window.FindName("CalloutButton")).Content);
                    Assert.Equal("Stamp", Assert.IsType<Button>(window.FindName("StampButton")).Content);
                    Assert.Equal("Import stamp", Assert.IsType<Button>(window.FindName("ImportStampButton")).Content);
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
                    MarkupPropertyTests.Await(window.PlacementSaved);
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
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement());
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
                    Assert.Equal(Visibility.Visible, Assert.IsType<StackPanel>(window.FindName("TextColorProperties")).Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<StackPanel>(window.FindName("CalloutProperties")).Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<StackPanel>(window.FindName("StrokeProperties")).Visibility);
                    var calloutProperties = Assert.IsType<StackPanel>(window.FindName("CalloutProperties"));
                    Assert.IsType<Button>(window.FindName("CalloutButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => calloutProperties.Visibility == Visibility.Visible);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<StackPanel>(window.FindName("StrokeProperties")).Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<StackPanel>(window.FindName("TextColorProperties")).Visibility);
                    Assert.Equal(InvariantNumber.Text(0), Assert.IsType<TextBox>(window.FindName("FillOpacityBox")).Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    MarkupPropertyTests.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Surface_host_hides_the_property_surface_for_the_stamp_tool()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement());
                try
                {
                    window.Show();
                    var thickness = Assert.IsType<TextBox>(window.FindName("ThicknessBox"));
                    ViewerTestHost.Until(() => thickness.Text == InvariantNumber.Text(3));
                    var stroke = Assert.IsType<StackPanel>(window.FindName("StrokeProperties"));
                    var text = Assert.IsType<StackPanel>(window.FindName("TextProperties"));
                    var callout = Assert.IsType<StackPanel>(window.FindName("CalloutProperties"));
                    var highlight = Assert.IsType<StackPanel>(window.FindName("HighlightProperties"));
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    Assert.IsType<Button>(window.FindName("StampButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed
                        && text.Visibility == Visibility.Collapsed
                        && callout.Visibility == Visibility.Collapsed
                        && highlight.Visibility == Visibility.Collapsed);
                    Assert.Equal(Visibility.Collapsed, stroke.Visibility);
                    Assert.Equal(Visibility.Collapsed, text.Visibility);
                    Assert.Equal(Visibility.Collapsed, callout.Visibility);
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    MarkupPropertyTests.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Surface_host_highlight_tool_shows_only_color()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement());
                try
                {
                    window.Show();
                    var thickness = Assert.IsType<TextBox>(window.FindName("ThicknessBox"));
                    ViewerTestHost.Until(() => thickness.Text == InvariantNumber.Text(3));
                    var highlight = Assert.IsType<StackPanel>(window.FindName("HighlightProperties"));
                    var stroke = Assert.IsType<StackPanel>(window.FindName("StrokeProperties"));
                    var text = Assert.IsType<StackPanel>(window.FindName("TextProperties"));
                    var callout = Assert.IsType<StackPanel>(window.FindName("CalloutProperties"));
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    Assert.IsType<Button>(window.FindName("HighlightButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => highlight.Visibility == Visibility.Visible);
                    Assert.Equal(Visibility.Collapsed, stroke.Visibility);
                    Assert.Equal(Visibility.Collapsed, text.Visibility);
                    Assert.Equal(Visibility.Collapsed, callout.Visibility);
                    var swatch = Assert.IsType<SolidColorBrush>(Assert.IsType<Button>(window.FindName("HighlightColorButton")).Background);
                    Assert.Equal(Colors.Yellow, swatch.Color);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Visible);
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    MarkupPropertyTests.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Surface_host_moves_between_pages_and_saves()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement());
                try
                {
                    var previous = Assert.IsType<Button>(window.FindName("PreviousPageButton"));
                    var next = Assert.IsType<Button>(window.FindName("NextPageButton"));
                    var save = Assert.IsType<Button>(window.FindName("SaveButton"));
                    var label = Assert.IsType<TextBlock>(window.FindName("PageLabel"));
                    Assert.Equal("Previous", previous.Content);
                    Assert.Equal("Next", next.Content);
                    Assert.Equal("Save", save.Content);
                    Assert.False(previous.IsEnabled);
                    Assert.False(next.IsEnabled);
                    Assert.False(save.IsEnabled);
                    Assert.Equal(string.Empty, label.Text);
                    window.Show();
                    var thickness = Assert.IsType<TextBox>(window.FindName("ThicknessBox"));
                    ViewerTestHost.Until(() => thickness.Text == InvariantNumber.Text(3));
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    Assert.Equal("1 / 2", label.Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    Assert.False(previous.IsEnabled);
                    Assert.True(next.IsEnabled);
                    next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2 / 2", label.Text);
                    Assert.True(previous.IsEnabled);
                    Assert.False(next.IsEnabled);
                    var source = PresentationSource.FromVisual(window);
                    Assert.NotNull(source);
                    var up = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.PageUp)
                    {
                        RoutedEvent = Keyboard.PreviewKeyDownEvent
                    };
                    window.RaiseEvent(up);
                    Assert.Equal("1 / 2", label.Text);
                    save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    Assert.Equal("1 / 2", label.Text);
                    Assert.True(save.IsEnabled);
                }
                finally
                {
                    window.Close();
                    MarkupPropertyTests.Await(window.PlacementSaved);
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
    public void Surface_host_loads_the_sample_through_the_session()
    {
        var settings = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement());
                try
                {
                    var label = Assert.IsType<TextBlock>(window.FindName("PageLabel"));
                    var save = Assert.IsType<Button>(window.FindName("SaveButton"));
                    Assert.Equal(string.Empty, label.Text);
                    Assert.False(save.IsEnabled);
                    window.Show();
                    var thickness = Assert.IsType<TextBox>(window.FindName("ThicknessBox"));
                    ViewerTestHost.Until(() => thickness.Text == InvariantNumber.Text(3));
                    var opening = window.LoadSampleAsync();
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    Assert.Equal("1 / 2", label.Text);
                    Assert.False(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.True(save.IsEnabled);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    MarkupPropertyTests.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
        }
    }
}
