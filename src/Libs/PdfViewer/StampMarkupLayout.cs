using System.Windows;
using System.Windows.Media;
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

    internal static Rect Bounds(StampMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (markup.PlacedSize is Size placed)
        {
            return new Rect(markup.Position, placed);
        }

        var nominal = Nominal(markup);
        return new Rect(
            markup.Position.X,
            markup.Position.Y,
            nominal.Width * markup.Scale,
            nominal.Height * markup.Scale);
    }

    internal static PdfMarkup BoundsMarkup(StampMarkup markup)
    {
        var bounds = Bounds(markup);
        return new PdfMarkup(
            MarkupKind.Rectangle,
            markup.Page,
            bounds.TopLeft,
            bounds.BottomRight,
            Colors.Black,
            1,
            PdfMarkup.MaximumOpacity);
    }

    internal static Point Centered(Point pointer, Size content, Size page)
    {
        return new Point(
            Along(pointer.X - (content.Width / 2), content.Width, page.Width),
            Along(pointer.Y - (content.Height / 2), content.Height, page.Height));
    }

    internal static bool Hits(StampMarkup markup, Point pagePoint)
    {
        ArgumentNullException.ThrowIfNull(markup);
        var bounds = Bounds(markup);
        return bounds.Width > 0 && bounds.Height > 0 && bounds.Contains(pagePoint);
    }

    internal static bool Hits(StampMarkup markup, Rect pageRect)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (pageRect.IsEmpty)
        {
            return false;
        }

        var bounds = Bounds(markup);
        return bounds.Width > 0 && bounds.Height > 0 && bounds.IntersectsWith(pageRect);
    }

    private static double Along(double origin, double span, double limit)
    {
        var grip = OverlayResources.Get<double>(OverlayResources.HandleSizeKey) / 2;
        var room = limit - span;
        if (room >= grip * 2)
        {
            return PagePoint.Clamp(origin, grip, room - grip);
        }

        if (room >= 0)
        {
            return PagePoint.Clamp(origin, 0, room);
        }

        return 0;
    }

    private static Size Nominal(StampMarkup markup)
    {
        if (markup.Drawing is not null)
        {
            return markup.PageSize;
        }

        if (markup.Image is BitmapSource image)
        {
            return new Size(image.PixelWidth, image.PixelHeight);
        }

        return new Size(
            OverlayResources.Get<double>(OverlayResources.StampWidthKey),
            OverlayResources.Get<double>(OverlayResources.StampHeightKey));
    }
}
