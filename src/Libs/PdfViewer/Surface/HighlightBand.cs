using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class HighlightBand
{
    internal static Rect Cover(PageFragment fragment, Drawing content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var ink = Ink(fragment, content);
        if (ink.IsEmpty || ink.Height <= 0)
        {
            return fragment.Bounds;
        }

        var height = fragment.Bounds.Height;
        var top = ink.Top + (ink.Height / 2) - (height / 2);
        return new Rect(fragment.Bounds.X, top, fragment.Bounds.Width, height);
    }

    internal static bool HitsText(Rect bounds, PageFragment fragment)
    {
        var area = fragment.Bounds;
        if (area.IsEmpty || bounds.IsEmpty)
        {
            return false;
        }

        area.Inflate(0, fragment.Bounds.Height);
        if (!area.IntersectsWith(bounds))
        {
            return false;
        }

        return bounds.Height <= fragment.Bounds.Height * 2 && bounds.Width <= Math.Max(fragment.Bounds.Width, fragment.Bounds.Height) * 2;
    }

    private static Rect Ink(PageFragment fragment, Drawing content)
    {
        var ink = Rect.Empty;
        PageDrawing.Visit(content, (drawing, transform) =>
        {
            if (drawing is not GeometryDrawing && drawing is not GlyphRunDrawing)
            {
                return;
            }

            var bounds = PageDrawing.Map(drawing.Bounds, transform);
            if (!HitsText(bounds, fragment))
            {
                return;
            }

            ink = ink.IsEmpty ? bounds : Rect.Union(ink, bounds);
        });
        return ink;
    }
}
