using System.Windows;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal static class StampMarkupLayout
{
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

        return new Size(
            OverlayResources.Get<double>(OverlayResources.StampWidthKey),
            OverlayResources.Get<double>(OverlayResources.StampHeightKey));
    }

    internal static Rect Bounds(StampMarkup markup)
    {
        var nominal = NominalSize(markup);
        return new Rect(
            markup.Position.X,
            markup.Position.Y,
            nominal.Width * markup.Scale,
            nominal.Height * markup.Scale);
    }
}
