using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal static class StampMarkupLayout
{
    internal const double Width = 120;
    internal const double Height = 36;
    internal const double LabelSize = 14;

    internal static readonly Color Ink = Colors.Red;

    internal static string Label(StampKind kind)
    {
        return kind switch
        {
            StampKind.Approved => "APPROVED",
            StampKind.Draft => "DRAFT",
            StampKind.Confidential => "CONFIDENTIAL",
            StampKind.Final => "FINAL",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    internal static Size NominalSize(StampMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (markup.Image is BitmapSource image)
        {
            return new Size(image.PixelWidth, image.PixelHeight);
        }

        return new Size(Width, Height);
    }

    internal static Rect Bounds(StampMarkup markup, double zoom)
    {
        var nominal = NominalSize(markup);
        return new Rect(
            markup.Position.X * zoom,
            markup.Position.Y * zoom,
            nominal.Width * markup.Scale * zoom,
            nominal.Height * markup.Scale * zoom);
    }
}
