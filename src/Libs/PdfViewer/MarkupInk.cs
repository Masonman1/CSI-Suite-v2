using System.Windows.Media;

namespace PdfViewer;

internal static class MarkupInk
{
    internal static SolidColorBrush Brush(Color color, double opacity)
    {
        var brush = new SolidColorBrush(color) { Opacity = opacity / PdfMarkup.MaximumOpacity };
        brush.Freeze();
        return brush;
    }
}
