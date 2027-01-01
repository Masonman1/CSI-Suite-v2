using System.Text;
using System.Windows;

namespace PdfViewer;

internal readonly record struct TextHit(string Text, IReadOnlyList<Rect> Bands);

internal static class TextSelection
{
    private const double WordGapFactor = 0.5;

    public static TextHit Hit(IReadOnlyList<PageFragment> fragments, Point start, Point end)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        var chosen = Selected(fragments, start, end);
        var text = new StringBuilder();
        var bands = new List<Rect>();
        PageFragment? prior = null;
        foreach (var index in chosen)
        {
            var fragment = fragments[index];
            if (text.Length > 0 && prior is PageFragment previous)
            {
                var same = previous.LineBox == fragment.LineBox;
                if (!same)
                {
                    text.Append('\n');
                }
                else if (WordGap(previous, fragment))
                {
                    text.Append(' ');
                }
            }

            text.Append(fragment.Text);
            prior = fragment;
            bands.Add(fragment.Bounds);
        }

        return new TextHit(text.ToString(), bands);
    }

    internal static IReadOnlyList<int> Selected(IReadOnlyList<PageFragment> fragments, Point start, Point end)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        if (fragments.Count == 0)
        {
            return Array.Empty<int>();
        }

        var lineOf = ReadingLines(fragments);
        var lineCount = 0;
        foreach (var line in lineOf)
        {
            if (line + 1 > lineCount)
            {
                lineCount = line + 1;
            }
        }

        if (lineCount == 0)
        {
            return Array.Empty<int>();
        }

        var startLine = LineAt(fragments, lineOf, lineCount, start.Y);
        var endLine = LineAt(fragments, lineOf, lineCount, end.Y);
        var startX = start.X;
        var endX = end.X;
        OrderSelection(ref startLine, ref endLine, ref startX, ref endX);

        var chosen = new List<int>();
        for (var index = 0; index < fragments.Count; index++)
        {
            var line = lineOf[index];
            if (line < startLine || line > endLine)
            {
                continue;
            }

            var bounds = fragments[index].Bounds;
            if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
            {
                continue;
            }

            if (Includes(bounds, line, startLine, endLine, startX, endX))
            {
                chosen.Add(index);
            }
        }

        return chosen;
    }

    private static void OrderSelection(ref int startLine, ref int endLine, ref double startX, ref double endX)
    {
        if (startLine > endLine || (startLine == endLine && startX > endX))
        {
            (startLine, endLine) = (endLine, startLine);
            (startX, endX) = (endX, startX);
        }
    }

    private static bool Includes(Rect bounds, int line, int startLine, int endLine, double startX, double endX)
    {
        if (startLine == endLine)
        {
            return bounds.Right > startX && bounds.Left < endX;
        }

        if (line == startLine)
        {
            return bounds.Right > startX;
        }

        if (line == endLine)
        {
            return bounds.Left < endX;
        }

        return true;
    }

    private static int[] ReadingLines(IReadOnlyList<PageFragment> fragments)
    {
        var lineOf = new int[fragments.Count];
        Array.Fill(lineOf, -1);
        var next = AssignLineIds(fragments, lineOf);
        if (next == 0)
        {
            return lineOf;
        }

        var top = new double[next];
        var left = new double[next];
        MeasureLineOrigins(fragments, lineOf, top, left);
        RankLines(fragments, lineOf, top, left, next);
        return lineOf;
    }

    private static int AssignLineIds(IReadOnlyList<PageFragment> fragments, int[] lineOf)
    {
        var next = 0;
        for (var index = 0; index < fragments.Count; index++)
        {
            if (!HasArea(fragments[index].Bounds))
            {
                continue;
            }

            var line = ExistingLine(fragments, lineOf, index);
            if (line < 0)
            {
                line = next;
                next++;
            }

            lineOf[index] = line;
        }

        return next;
    }

    private static int ExistingLine(IReadOnlyList<PageFragment> fragments, int[] lineOf, int index)
    {
        for (var earlier = 0; earlier < index; earlier++)
        {
            if (lineOf[earlier] < 0 || !PageFragments.SameLine(fragments[earlier], fragments[index]))
            {
                continue;
            }

            return lineOf[earlier];
        }

        return -1;
    }

    private static void MeasureLineOrigins(
        IReadOnlyList<PageFragment> fragments,
        int[] lineOf,
        double[] top,
        double[] left)
    {
        Array.Fill(top, double.PositiveInfinity);
        Array.Fill(left, double.PositiveInfinity);
        for (var index = 0; index < fragments.Count; index++)
        {
            var line = lineOf[index];
            if (line < 0)
            {
                continue;
            }

            var bounds = fragments[index].Bounds;
            if (bounds.Top < top[line])
            {
                top[line] = bounds.Top;
            }

            if (bounds.Left < left[line])
            {
                left[line] = bounds.Left;
            }
        }
    }

    private static void RankLines(
        IReadOnlyList<PageFragment> fragments,
        int[] lineOf,
        double[] top,
        double[] left,
        int next)
    {
        var order = new int[next];
        for (var line = 0; line < next; line++)
        {
            order[line] = line;
        }

        Array.Sort(order, (first, second) =>
        {
            var vertical = top[first].CompareTo(top[second]);
            return vertical != 0 ? vertical : left[first].CompareTo(left[second]);
        });

        var rank = new int[next];
        for (var place = 0; place < next; place++)
        {
            rank[order[place]] = place;
        }

        for (var index = 0; index < fragments.Count; index++)
        {
            if (lineOf[index] >= 0)
            {
                lineOf[index] = rank[lineOf[index]];
            }
        }
    }

    private static int LineAt(IReadOnlyList<PageFragment> fragments, int[] lineOf, int lineCount, double y)
    {
        var best = 0;
        var bestDistance = double.PositiveInfinity;
        for (var line = 0; line < lineCount; line++)
        {
            if (!TrySpan(fragments, lineOf, line, out var top, out var bottom))
            {
                continue;
            }

            var distance = y < top ? top - y : y > bottom ? y - bottom : 0;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = line;
            }
        }

        return best;
    }

    private static bool TrySpan(IReadOnlyList<PageFragment> fragments, int[] lineOf, int line, out double top, out double bottom)
    {
        top = 0;
        bottom = 0;
        var found = false;
        for (var index = 0; index < fragments.Count; index++)
        {
            if (lineOf[index] != line)
            {
                continue;
            }

            var bounds = fragments[index].Bounds;
            if (!found)
            {
                top = bounds.Top;
                bottom = bounds.Bottom;
                found = true;
                continue;
            }

            if (bounds.Top < top)
            {
                top = bounds.Top;
            }

            if (bounds.Bottom > bottom)
            {
                bottom = bounds.Bottom;
            }
        }

        return found;
    }

    private static bool HasArea(Rect bounds)
    {
        return !bounds.IsEmpty && bounds.Width > 0 && bounds.Height > 0;
    }

    private static bool WordGap(PageFragment left, PageFragment right)
    {
        var gap = right.Bounds.Left - left.Bounds.Right;
        if (gap <= 0)
        {
            return false;
        }

        var wider = Math.Max(AverageGlyphWidth(left), AverageGlyphWidth(right));
        return gap > wider * WordGapFactor;
    }

    private static double AverageGlyphWidth(PageFragment fragment)
    {
        if (fragment.Text.Length == 0)
        {
            return fragment.Bounds.Width;
        }

        return fragment.Bounds.Width / fragment.Text.Length;
    }
}
