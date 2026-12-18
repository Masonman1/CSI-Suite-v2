using System.Windows;

namespace PdfViewer;

internal static class HighlightSnap
{
    private const double XHeightRatio = 0.5;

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

        var bands = LineBands(matched);
        var union = Union(bands);
        if (union.Width < MarkupSession.MinimumSize || union.Height < MarkupSession.MinimumSize)
        {
            return false;
        }

        hit = bands;
        bounds = union;
        return true;
    }

    internal static IReadOnlyList<Rect> Bands(IReadOnlyList<Rect> glyphs)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        var matched = new List<Rect>(glyphs.Count);
        foreach (var glyph in glyphs)
        {
            if (!glyph.IsEmpty)
            {
                matched.Add(glyph);
            }
        }

        if (matched.Count == 0)
        {
            return Array.Empty<Rect>();
        }

        return LineBands(matched);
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

    private static IReadOnlyList<Rect> LineBands(List<Rect> glyphs)
    {
        if (glyphs.Count < 2)
        {
            return [OnXHeight(glyphs[0])];
        }

        var ordered = new List<Rect>(glyphs);
        ordered.Sort(CompareBands);
        var lines = new List<List<Rect>>();
        foreach (var glyph in ordered)
        {
            List<Rect>? line = null;
            foreach (var candidate in lines)
            {
                if (SameLine(candidate, glyph))
                {
                    line = candidate;
                    break;
                }
            }

            if (line is null)
            {
                line = [];
                lines.Add(line);
            }

            line.Add(glyph);
        }

        var bands = new Rect[lines.Count];
        for (var index = 0; index < lines.Count; index++)
        {
            bands[index] = OnXHeight(Union(lines[index]));
        }

        return bands;
    }

    private static Rect OnXHeight(Rect box)
    {
        var offset = box.Height * (1 - XHeightRatio) / 2;
        return new Rect(box.Left, box.Top + offset, box.Width, box.Height);
    }

    private static int CompareBands(Rect left, Rect right)
    {
        var top = left.Top.CompareTo(right.Top);
        return top != 0 ? top : left.Left.CompareTo(right.Left);
    }

    private static bool SameLine(List<Rect> line, Rect glyph)
    {
        return PageFragments.SameTextLine(Union(line), glyph);
    }

    private static Rect Union(IReadOnlyList<Rect> glyphs)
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
