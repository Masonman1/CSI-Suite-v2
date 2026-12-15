using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class TextMarkupLayout
{
    internal const string FontFamily = "Segoe UI";
    internal const double BorderDip = 1;

    internal static FormattedText Create(string text, double emSize, Brush foreground, double pixelsPerDip, double? maxWidth, double? maxHeight)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily),
            emSize,
            foreground,
            pixelsPerDip);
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
        if (markup.Kind == TextMarkupKind.TextBox)
        {
            return new Rect(markup.Start, markup.End).Contains(pagePoint);
        }

        if (markup.Text.Length == 0)
        {
            return false;
        }

        var formatted = Create(markup.Text, markup.FontSize, Brushes.Black, 1, null, null);
        var bounds = new Rect(markup.Start.X, markup.Start.Y, formatted.Width, formatted.Height);
        return bounds.Contains(pagePoint);
    }
}
