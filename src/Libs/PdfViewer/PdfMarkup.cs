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
    internal const double MinimumOpacity = 0;
    internal const double MaximumOpacity = 100;

    public PdfMarkup(MarkupKind kind, int page, Point start, Point end, Color color, double thickness, double opacity)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (!IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        if (!IsOpacity(opacity))
        {
            throw new ArgumentOutOfRangeException(nameof(opacity));
        }

        Kind = kind;
        Page = page;
        Start = start;
        End = end;
        Color = color;
        Thickness = thickness;
        Opacity = opacity;
    }

    public MarkupKind Kind { get; }

    public int Page { get; }

    public Point Start { get; }

    public Point End { get; }

    public Color Color { get; }

    public double Thickness { get; }

    public double Opacity { get; }

    public PdfMarkup With(Color color, double thickness, double opacity)
    {
        return new PdfMarkup(Kind, Page, Start, End, color, thickness, opacity);
    }

    internal static bool IsThickness(double thickness)
    {
        return !double.IsNaN(thickness) && !double.IsInfinity(thickness) && thickness > 0;
    }

    internal static bool IsOpacity(double opacity)
    {
        return !double.IsNaN(opacity) && !double.IsInfinity(opacity) && opacity >= MinimumOpacity && opacity <= MaximumOpacity;
    }
}
