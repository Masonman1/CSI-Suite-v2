using System.Windows;

namespace PdfViewer;

internal static class HighlightSnap
{
    internal static bool TryBounds(IReadOnlyList<Rect> glyphs, Point start, Point end, out Rect bounds)
    {
        return TryFit(glyphs, start, end, out _, out bounds);
    }

    internal static bool TryFit(IReadOnlyList<Rect> glyphs, Point start, Point end, out IReadOnlyList<Rect> hit, out Rect bounds)
    {
        hit = Array.Empty<Rect>();
        bounds = Rect.Empty;
        ArgumentNullException.ThrowIfNull(glyphs);
        if (glyphs.Count == 0 || !Covers(glyphs, start, end))
        {
            return false;
        }

        var matched = new List<Rect>();
        foreach (var glyph in glyphs)
        {
            if (glyph.IsEmpty || !UnderPointer(glyph, start, end))
            {
                continue;
            }

            matched.Add(glyph);
        }

        if (matched.Count == 0)
        {
            return false;
        }

        var union = Union(matched);
        if (union.Width < MarkupSession.MinimumSize || union.Height < MarkupSession.MinimumSize)
        {
            return false;
        }

        hit = matched;
        bounds = union;
        return true;
    }

    internal static bool Near(IReadOnlyList<Rect> glyphs, Point point)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        foreach (var glyph in glyphs)
        {
            if (glyph.IsEmpty)
            {
                continue;
            }

            var near = glyph;
            near.Inflate(MarkupSession.HitSlop, MarkupSession.HitSlop);
            if (near.Contains(point))
            {
                return true;
            }
        }

        return false;
    }

    private static Rect Union(List<Rect> glyphs)
    {
        var left = glyphs[0].Left;
        var top = glyphs[0].Top;
        var right = glyphs[0].Right;
        var bottom = glyphs[0].Bottom;
        for (var index = 1; index < glyphs.Count; index++)
        {
            var glyph = glyphs[index];
            left = Math.Min(left, glyph.Left);
            top = Math.Min(top, glyph.Top);
            right = Math.Max(right, glyph.Right);
            bottom = Math.Max(bottom, glyph.Bottom);
        }

        return new Rect(new Point(left, top), new Point(right, bottom));
    }

    private static bool Covers(IReadOnlyList<Rect> glyphs, Point start, Point end)
    {
        foreach (var glyph in glyphs)
        {
            if (glyph.Contains(start) || glyph.Contains(end))
            {
                return true;
            }
        }

        return false;
    }

    private static bool UnderPointer(Rect glyph, Point start, Point end)
    {
        if (glyph.Contains(start) || glyph.Contains(end))
        {
            return true;
        }

        var left = Math.Min(start.X, end.X);
        var right = Math.Max(start.X, end.X);
        var top = Math.Min(start.Y, end.Y);
        var bottom = Math.Max(start.Y, end.Y);
        if (right - left < MarkupSession.MinimumSize)
        {
            var midX = (left + right) / 2;
            left = midX - MarkupSession.MinimumSize;
            right = midX + MarkupSession.MinimumSize;
        }

        if (bottom - top < MarkupSession.MinimumSize)
        {
            var midY = (top + bottom) / 2;
            top = midY - MarkupSession.MinimumSize;
            bottom = midY + MarkupSession.MinimumSize;
        }

        return glyph.IntersectsWith(new Rect(new Point(left, top), new Point(right, bottom)));
    }
}
