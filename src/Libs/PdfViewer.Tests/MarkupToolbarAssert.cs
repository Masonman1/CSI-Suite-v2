using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Xunit;

namespace PdfViewer.Tests;

internal static class MarkupToolbarAssert
{
    internal static string Label(FrameworkElement root, string name)
    {
        var button = Assert.IsType<Button>(root.FindName(name));
        var content = Assert.IsType<StackPanel>(button.Content);
        return Assert.IsType<TextBlock>(content.Children[1]).Text;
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
        var content = Assert.IsType<StackPanel>(button.Content);
        Assert.Equal(2, content.Children.Count);
        var image = Assert.IsType<Image>(content.Children[0]);
        Assert.Equal(size, image.Width);
        Assert.Equal(size, image.Height);
        var bitmap = Assert.IsType<BitmapImage>(image.Source);
        Assert.EndsWith(file, bitmap.UriSource.OriginalString, StringComparison.OrdinalIgnoreCase);
        var text = Assert.IsType<TextBlock>(content.Children[1]);
        Assert.Equal(label, text.Text);
        Assert.Equal(fontSize, text.FontSize);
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
