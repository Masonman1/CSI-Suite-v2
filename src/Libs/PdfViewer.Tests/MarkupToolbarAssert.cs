using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Xunit;

namespace PdfViewer.Tests;

internal static class MarkupToolbarAssert
{
    internal static string Label(FrameworkElement root, string name)
    {
        var button = Assert.IsType<Button>(root.FindName(name));
        var content = Assert.IsType<StackPanel>(button.Content);
        var labelArea = Assert.IsType<Border>(content.Children[1]);
        return Assert.IsType<TextBlock>(labelArea.Child).Text;
    }

    internal static void Tool(
        FrameworkElement root,
        string name,
        string label,
        string file,
        double size,
        double fontSize,
        Thickness margin)
    {
        var button = Assert.IsType<Button>(root.FindName(name));
        Assert.Equal(name, button.Name);
        Assert.Equal(margin, button.Margin);
        Assert.Equal(new Thickness(0), button.Padding);
        Assert.Equal(new Thickness(0), button.BorderThickness);
        var content = Assert.IsType<StackPanel>(button.Content);
        Assert.Equal(2, content.Children.Count);
        var iconArea = Assert.IsType<Border>(content.Children[0]);
        var labelArea = Assert.IsType<Border>(content.Children[1]);
        Assert.Equal(new Thickness(1, 1, 1, 0), iconArea.BorderThickness);
        Assert.Equal(new Thickness(1, 0, 1, 1), labelArea.BorderThickness);
        var image = Assert.IsType<Image>(iconArea.Child);
        Assert.Equal(size, image.Width);
        Assert.Equal(size, image.Height);
        Assert.Equal(Stretch.None, image.Stretch);
        Assert.Equal(BitmapScalingMode.NearestNeighbor, RenderOptions.GetBitmapScalingMode(image));
        var bitmap = Assert.IsType<BitmapImage>(image.Source);
        Assert.EndsWith(file, bitmap.UriSource.OriginalString, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(32, bitmap.PixelWidth);
        Assert.Equal(32, bitmap.PixelHeight);
        var text = Assert.IsType<TextBlock>(labelArea.Child);
        Assert.Equal(label, text.Text);
        Assert.Equal(fontSize, text.FontSize);
        Assert.Equal(Assert.IsType<Thickness>(root.FindResource("App.MarkupLabelPadding")), labelArea.Padding);
        Assert.Equal(0, iconArea.Margin.Bottom + labelArea.Margin.Top);
    }

    internal static void Seamless(Button button)
    {
        var content = Assert.IsType<StackPanel>(button.Content);
        var iconArea = Assert.IsType<Border>(content.Children[0]);
        var labelArea = Assert.IsType<Border>(content.Children[1]);
        var iconBottom = iconArea.TranslatePoint(new Point(0, iconArea.ActualHeight), button);
        var labelTop = labelArea.TranslatePoint(new Point(0, 0), button);
        Assert.Equal(iconBottom.Y, labelTop.Y);
        Assert.Equal(0, iconArea.BorderThickness.Bottom);
        Assert.Equal(0, labelArea.BorderThickness.Top);
        var text = Assert.IsType<TextBlock>(labelArea.Child);
        var textTop = text.TranslatePoint(new Point(0, 0), labelArea);
        var textBottom = text.TranslatePoint(new Point(0, text.ActualHeight), labelArea);
        Assert.Equal(labelArea.Padding.Top, textTop.Y);
        Assert.Equal(labelArea.Padding.Bottom + labelArea.BorderThickness.Bottom, labelArea.ActualHeight - textBottom.Y);
        Assert.True(button.ActualHeight >= iconArea.ActualHeight + labelArea.ActualHeight);
        Assert.True(button.ActualWidth >= Math.Max(iconArea.ActualWidth, labelArea.ActualWidth));
    }

    internal static void GroupSeparator(Panel bar, int spaceIndex, double width, double buttonHeight)
    {
        Assert.Equal(" ", Assert.IsType<TextBlock>(bar.Children[spaceIndex]).Text);
        var separator = Assert.IsType<Border>(bar.Children[spaceIndex + 1]);
        Assert.Equal(width, separator.Width);
        Assert.Equal(buttonHeight, separator.ActualHeight);
        Assert.Equal(" ", Assert.IsType<TextBlock>(bar.Children[spaceIndex + 2]).Text);
    }
}
