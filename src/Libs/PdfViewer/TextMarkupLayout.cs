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

    internal static bool Hits(TextMarkup markup, Point pagePoint)
    {
        ArgumentNullException.ThrowIfNull(markup);
        return Bounds(markup).Contains(pagePoint);
    }

    internal static bool Hits(TextMarkup markup, Rect pageRect)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (pageRect.Width < 0 || pageRect.Height < 0)
        {
            return false;
        }

        var bounds = Bounds(markup);
        return bounds.Width > 0 && bounds.Height > 0 && bounds.IntersectsWith(pageRect);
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
        return new Rect(markup.Start.X, markup.Start.Y, formatted.Width, formatted.Height);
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
