using System.Windows;
using PdfLibrary.Builder;
using PdfLibrary.Content;
using PdfLibrary.Document;

namespace PdfViewer;

internal readonly record struct PageFragment(
    string Text,
    Rect Bounds,
    Rect LineBox,
    string FontName,
    double FontSize);

internal static class PageFragments
{
    private const double DipScale = PdfUnits.DipPerInch / PdfUnits.PointsPerInch;
    private const double TallLineFactor = 2;
    private const double LineGapFactor = 6;

    public static IReadOnlyList<PageFragment> Read(PdfPage? page)
    {
        if (page is null)
        {
            return Array.Empty<PageFragment>();
        }

        var geometry = page.GetGeometry(DipScale);
        var (_, source) = page.ExtractTextWithFragments();
        if (source is null || source.Count == 0)
        {
            return Array.Empty<PageFragment>();
        }

        var runs = new List<Run>(source.Count);
        foreach (var fragment in source)
        {
            if (string.IsNullOrEmpty(fragment.Text) || fragment.FontSize <= 0 || fragment.Width <= 0)
            {
                continue;
            }

            var bounds = ToPage(geometry, fragment);
            if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
            {
                continue;
            }

            runs.Add(new Run(fragment.Text, bounds, fragment.FontSize, Font(fragment)));
        }

        if (runs.Count == 0)
        {
            return Array.Empty<PageFragment>();
        }

        var lines = LineBoxes(runs);
        var result = new PageFragment[runs.Count];
        for (var index = 0; index < runs.Count; index++)
        {
            var run = runs[index];
            result[index] = new PageFragment(run.Text, run.Bounds, lines[index], run.FontName, run.FontSize);
        }

        return result;
    }

    private static Rect ToPage(PageGeometry geometry, TextFragment fragment)
    {
        var mapped = geometry.MapRectToImage(new PdfRect(
            fragment.X,
            fragment.Y,
            fragment.X + fragment.Width,
            fragment.Y + fragment.FontSize));
        var x = mapped.Width < 0 ? mapped.X + mapped.Width : mapped.X;
        var y = mapped.Height < 0 ? mapped.Y + mapped.Height : mapped.Y;
        return new Rect(x, y, Math.Abs(mapped.Width), Math.Abs(mapped.Height));
    }

    private static string Font(TextFragment fragment)
    {
        if (!string.IsNullOrEmpty(fragment.BaseFontName))
        {
            return fragment.BaseFontName;
        }

        return fragment.FontName ?? string.Empty;
    }

    private static Rect[] LineBoxes(List<Run> runs)
    {
        var limit = NormalHeight(runs) * TallLineFactor;
        var lineOf = new int[runs.Count];
        Array.Fill(lineOf, -1);
        var boxes = new List<Rect>();
        for (var index = 0; index < runs.Count; index++)
        {
            var bounds = runs[index].Bounds;
            if (bounds.Height > limit)
            {
                continue;
            }

            var line = -1;
            for (var earlier = 0; earlier < index; earlier++)
            {
                if (lineOf[earlier] < 0 || !SameTextLine(runs[earlier].Bounds, bounds))
                {
                    continue;
                }

                line = lineOf[earlier];
                break;
            }

            if (line < 0)
            {
                line = boxes.Count;
                boxes.Add(bounds);
            }
            else
            {
                boxes[line] = Rect.Union(boxes[line], bounds);
            }

            lineOf[index] = line;
        }

        var result = new Rect[runs.Count];
        for (var index = 0; index < runs.Count; index++)
        {
            var line = lineOf[index];
            result[index] = line < 0 ? Rect.Empty : boxes[line];
        }

        return result;
    }

    internal static bool SameLine(PageFragment left, PageFragment right)
    {
        if (!left.LineBox.IsEmpty && !right.LineBox.IsEmpty)
        {
            return left.LineBox == right.LineBox;
        }

        return SameTextLine(left.Bounds, right.Bounds);
    }

    internal static bool SameTextLine(Rect left, Rect right)
    {
        var overlap = Math.Min(left.Bottom, right.Bottom) - Math.Max(left.Top, right.Top);
        if (overlap <= 0)
        {
            return false;
        }

        var span = Math.Min(left.Height, right.Height);
        if (overlap * 2 < span)
        {
            return false;
        }

        return HorizontalGap(left, right) <= Math.Max(left.Height, right.Height) * LineGapFactor;
    }

    private static double NormalHeight(List<Run> runs)
    {
        var heights = new double[runs.Count];
        for (var index = 0; index < runs.Count; index++)
        {
            heights[index] = runs[index].Bounds.Height;
        }

        Array.Sort(heights);
        return heights[(heights.Length - 1) / 2];
    }

    private static double HorizontalGap(Rect left, Rect right)
    {
        if (left.Right < right.Left)
        {
            return right.Left - left.Right;
        }

        if (right.Right < left.Left)
        {
            return left.Left - right.Right;
        }

        return 0;
    }

    private readonly record struct Run(string Text, Rect Bounds, double FontSize, string FontName);
}
