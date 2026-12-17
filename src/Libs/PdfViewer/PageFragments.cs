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
        var lineOf = new int[runs.Count];
        var boxes = new List<Rect>();
        for (var index = 0; index < runs.Count; index++)
        {
            var line = -1;
            for (var earlier = 0; earlier < index; earlier++)
            {
                if (!SharesLine(runs[earlier].Bounds, runs[index].Bounds))
                {
                    continue;
                }

                line = lineOf[earlier];
                break;
            }

            if (line < 0)
            {
                line = boxes.Count;
                boxes.Add(runs[index].Bounds);
            }
            else
            {
                boxes[line] = Rect.Union(boxes[line], runs[index].Bounds);
            }

            lineOf[index] = line;
        }

        var result = new Rect[runs.Count];
        for (var index = 0; index < runs.Count; index++)
        {
            result[index] = boxes[lineOf[index]];
        }

        return result;
    }

    private static bool SharesLine(Rect left, Rect right)
    {
        return Math.Min(left.Bottom, right.Bottom) > Math.Max(left.Top, right.Top);
    }

    private readonly record struct Run(string Text, Rect Bounds, double FontSize, string FontName);
}
