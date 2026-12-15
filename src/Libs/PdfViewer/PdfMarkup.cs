using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal enum MarkupKind
{
    Line,
    Rectangle
}

internal sealed class PdfMarkup
{
    public PdfMarkup(MarkupKind kind, int page, Point start, Point end, Color color, double thickness)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (!IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        Kind = kind;
        Page = page;
        Start = start;
        End = end;
        Color = color;
        Thickness = thickness;
    }

    public MarkupKind Kind { get; }

    public int Page { get; }

    public Point Start { get; }

    public Point End { get; }

    public Color Color { get; }

    public double Thickness { get; }

    internal static bool IsThickness(double thickness)
    {
        return !double.IsNaN(thickness) && !double.IsInfinity(thickness) && thickness > 0;
    }
}
