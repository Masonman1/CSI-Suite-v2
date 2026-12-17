using System.Windows;

namespace PdfViewer;

internal static class HighlightSnap
{
    internal static bool TryBounds(IReadOnlyList<Rect> glyphs, Point start, Point end, out Rect bounds)
    {
        bounds = Rect.Empty;
        ArgumentNullException.ThrowIfNull(glyphs);
        if (glyphs.Count == 0 || !Covers(glyphs, start, end))
        {
            return false;
        }

        var hit = false;
        var left = 0.0;
        var top = 0.0;
        var right = 0.0;
        var bottom = 0.0;
        foreach (var glyph in glyphs)
        {
            if (glyph.IsEmpty || !UnderPointer(glyph, start, end))
            {
                continue;
            }

            if (!hit)
            {
                left = glyph.Left;
                top = glyph.Top;
                right = glyph.Right;
                bottom = glyph.Bottom;
                hit = true;
                continue;
            }

            left = Math.Min(left, glyph.Left);
            top = Math.Min(top, glyph.Top);
            right = Math.Max(right, glyph.Right);
            bottom = Math.Max(bottom, glyph.Bottom);
        }

        if (!hit || right - left < MarkupSession.MinimumSize || bottom - top < MarkupSession.MinimumSize)
        {
            return false;
        }

        bounds = new Rect(new Point(left, top), new Point(right, bottom));
        return true;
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
