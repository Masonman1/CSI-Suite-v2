using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class TextMarkupLayout
{
    internal static FormattedText Create(string text, double emSize, Brush foreground, double pixelsPerDip, double? maxWidth, double? maxHeight)
    {
        return Create(text, emSize, foreground, pixelsPerDip, maxWidth, maxHeight, TextStyle.Default);
    }

    internal static FormattedText Create(string text, double emSize, Brush foreground, double pixelsPerDip, double? maxWidth, double? maxHeight, TextStyle style)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            Typeface(style),
            emSize,
            foreground,
            pixelsPerDip)
        {
            TextAlignment = style.Alignment
        };
        if (style.Underline)
        {
            formatted.SetTextDecorations(TextDecorations.Underline);
        }

        if (maxWidth is double width)
        {
            formatted.MaxTextWidth = width;
        }

        if (maxHeight is double height)
        {
            formatted.MaxTextHeight = height;
        }

        return formatted;
    }

    internal static double Baseline(double emSize, TextStyle style, double pixelsPerDip)
    {
        return Create("x", emSize, Brushes.Black, pixelsPerDip, null, null, style).Baseline;
    }

    internal static Point TypewriterOrigin(Point baseline, double emSize, TextStyle style, double pixelsPerDip)
    {
        return new Point(baseline.X, baseline.Y - Baseline(emSize, style, pixelsPerDip));
    }

    internal static Point Origin(TextMarkup markup, double pixelsPerDip)
    {
        ArgumentNullException.ThrowIfNull(markup);
        return markup.Kind == TextMarkupKind.Typewriter
            ? TypewriterOrigin(markup.Start, markup.FontSize, markup.Style, pixelsPerDip)
            : markup.Start;
    }

    internal static Rect Frame(TextMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        var bounds = Bounds(markup);
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return Rect.Empty;
        }

        if (markup.Kind != TextMarkupKind.Typewriter)
        {
            return bounds;
        }

        bounds.Inflate(OverlayResources.Get<double>(OverlayResources.TextPadKey), OverlayResources.Get<double>(OverlayResources.TextPadKey));
        return bounds;
    }

    internal static void VisitCorners(TextMarkup markup, Action<Point> visit)
    {
        ArgumentNullException.ThrowIfNull(markup);
        ArgumentNullException.ThrowIfNull(visit);
        var bounds = Frame(markup);
        if (bounds.IsEmpty)
        {
            return;
        }

        visit(bounds.TopLeft);
        visit(bounds.TopRight);
        visit(bounds.BottomRight);
        visit(bounds.BottomLeft);
    }

    internal static bool Hits(TextMarkup markup, Point pagePoint)
    {
        ArgumentNullException.ThrowIfNull(markup);
        return HitBounds(markup).Contains(pagePoint);
    }

    internal static bool Hits(TextMarkup markup, Rect pageRect)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (pageRect.Width < 0 || pageRect.Height < 0)
        {
            return false;
        }

        var bounds = HitBounds(markup);
        return bounds.Width > 0 && bounds.Height > 0 && bounds.IntersectsWith(pageRect);
    }

    private static Rect HitBounds(TextMarkup markup)
    {
        return markup.Kind == TextMarkupKind.Typewriter ? Frame(markup) : Bounds(markup);
    }

    private static Rect Bounds(TextMarkup markup)
    {
        if (markup.Kind == TextMarkupKind.TextBox)
        {
            return new Rect(markup.Start, markup.End);
        }

        if (markup.Text.Length == 0)
        {
            return Rect.Empty;
        }

        var formatted = Create(markup.Text, markup.FontSize, Brushes.Black, 1, null, null, markup.Style);
        var origin = TypewriterOrigin(markup.Start, markup.FontSize, markup.Style, 1);
        return new Rect(origin.X, origin.Y, formatted.Width, formatted.Height);
    }

    private static Typeface Typeface(TextStyle style)
    {
        return new Typeface(
            new FontFamily(style.FontFamily),
            style.Italic ? FontStyles.Italic : FontStyles.Normal,
            style.Bold ? FontWeights.Bold : FontWeights.Normal,
            FontStretches.Normal);
    }
}
