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

    internal static IReadOnlyList<Rect> Lines(
        IReadOnlyList<PageFragment> fragments,
        IReadOnlyList<Rect> covers,
        Rect drag)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        ArgumentNullException.ThrowIfNull(covers);
        if (fragments.Count != covers.Count)
        {
            throw new ArgumentException("Highlight covers must match the page fragments.", nameof(covers));
        }

        var bands = new List<Rect>();
        var taken = new bool[fragments.Count];
        for (var index = 0; index < fragments.Count; index++)
        {
            if (taken[index] || !Hits(covers[index], drag))
            {
                continue;
            }

            taken[index] = true;
            var lineTaken = new bool[fragments.Count];
            lineTaken[index] = true;
            var left = fragments[index].Bounds.Left;
            var right = fragments[index].Bounds.Right;
            var bottom = covers[index].Bottom;
            var fontSize = PdfUnits.ToDips(fragments[index].FontSize);
            var joined = true;
            while (joined)
            {
                joined = false;
                for (var other = 0; other < fragments.Count; other++)
                {
                    if (taken[other] || !Hits(covers[other], drag) || !SameLineAs(fragments, lineTaken, other))
                    {
                        continue;
                    }

                    taken[other] = true;
                    lineTaken[other] = true;
                    joined = true;
                    left = Math.Min(left, fragments[other].Bounds.Left);
                    right = Math.Max(right, fragments[other].Bounds.Right);
                    bottom = Math.Max(bottom, covers[other].Bottom);
                    fontSize = Math.Max(fontSize, PdfUnits.ToDips(fragments[other].FontSize));
                }
            }

            var top = bottom - fontSize;
            if (right > left && fontSize > 0)
            {
                bands.Add(new Rect(left, top, right - left, fontSize));
            }
        }

        return bands;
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

    private static bool Hits(Rect cover, Rect drag)
    {
        return !cover.IsEmpty && cover.Width > 0 && cover.Height > 0 && cover.IntersectsWith(drag);
    }

    private static bool SameLineAs(IReadOnlyList<PageFragment> fragments, bool[] lineTaken, int other)
    {
        for (var member = 0; member < fragments.Count; member++)
        {
            if (lineTaken[member] && SameLine(fragments[member], fragments[other]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool SameLine(PageFragment left, PageFragment right)
    {
        if (!left.LineBox.IsEmpty && !right.LineBox.IsEmpty)
        {
            return left.LineBox == right.LineBox;
        }

        return PageFragments.SameTextLine(left.Bounds, right.Bounds);
    }
}
