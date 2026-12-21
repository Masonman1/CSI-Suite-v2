using System.Windows.Media;

namespace PdfViewer;

internal static class SurfaceFill
{
    internal static Brush? Brush(Color fill, double opacity)
    {
        if (fill.A == 0 || opacity <= 0)
        {
            return null;
        }

        var brush = new SolidColorBrush(fill) { Opacity = opacity / SurfaceCallout.MaximumOpacity };
        brush.Freeze();
        return brush;
    }
}
