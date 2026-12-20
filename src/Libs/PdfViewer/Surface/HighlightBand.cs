using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class HighlightBand
{
    internal static IReadOnlyList<Rect> Covers(IReadOnlyList<PageFragment> fragments, Drawing content)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        ArgumentNullException.ThrowIfNull(content);
        var ink = new Rect[fragments.Count];
        for (var index = 0; index < ink.Length; index++)
        {
            ink[index] = Rect.Empty;
        }

        PageDrawing.Visit(content, (drawing, transform) =>
        {
            if (drawing is not GeometryDrawing && drawing is not GlyphRunDrawing)
            {
                return;
            }

            var bounds = PageDrawing.Map(drawing.Bounds, transform);
            for (var index = 0; index < fragments.Count; index++)
            {
                if (!HitsGlyph(bounds, fragments[index]))
                {
                    continue;
                }

                ink[index] = ink[index].IsEmpty ? bounds : Rect.Union(ink[index], bounds);
            }
        });

        var covers = new Rect[fragments.Count];
        for (var index = 0; index < fragments.Count; index++)
        {
            covers[index] = Cover(fragments[index], ink[index]);
        }

        return covers;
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

    private static Rect Cover(PageFragment fragment, Rect ink)
    {
        if (ink.IsEmpty || ink.Height <= 0)
        {
            return fragment.Bounds;
        }

        return new Rect(fragment.Bounds.X, ink.Top, fragment.Bounds.Width, ink.Height);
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
