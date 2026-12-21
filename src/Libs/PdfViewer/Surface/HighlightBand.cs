using System.Windows;

namespace PdfViewer;

internal static class HighlightBand
{
    internal static IReadOnlyList<Rect> Lines(IReadOnlyList<PageFragment> fragments, Rect drag)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        var bands = new List<Rect>();
        var taken = new bool[fragments.Count];
        for (var index = 0; index < fragments.Count; index++)
        {
            if (taken[index] || !Hits(fragments[index].Bounds, drag))
            {
                continue;
            }

            taken[index] = true;
            var lineTaken = new bool[fragments.Count];
            lineTaken[index] = true;
            var band = fragments[index].Bounds;
            var joined = true;
            while (joined)
            {
                joined = false;
                for (var other = 0; other < fragments.Count; other++)
                {
                    if (taken[other] || !SameLineAs(fragments, lineTaken, other))
                    {
                        continue;
                    }

                    taken[other] = true;
                    lineTaken[other] = true;
                    joined = true;
                    band = Rect.Union(band, fragments[other].Bounds);
                }
            }

            if (band.Width > 0 && band.Height > 0)
            {
                bands.Add(band);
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

    private static bool Hits(Rect bounds, Rect drag)
    {
        return !bounds.IsEmpty && bounds.Width > 0 && bounds.Height > 0 && bounds.IntersectsWith(drag);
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
