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

        return new Rect(fragment.Bounds.X, ink.Top, fragment.Bounds.Width, ink.Height);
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
            if (!HitsGlyph(bounds, fragment))
            {
                return;
            }

            ink = ink.IsEmpty ? bounds : Rect.Union(ink, bounds);
        });
        return ink;
    }

    private static bool HitsGlyph(Rect bounds, PageFragment fragment)
    {
        var area = fragment.Bounds;
        if (area.IsEmpty || bounds.IsEmpty || bounds.Height <= 0 || bounds.Width <= 0)
        {
            return false;
        }

        if (bounds.Height > area.Height * 2)
        {
            return false;
        }

        if (bounds.Right <= area.Left || bounds.Left >= area.Right)
        {
            return false;
        }

        var center = bounds.Top + (bounds.Height / 2);
        return center >= area.Top && center <= area.Bottom;
    }
}
