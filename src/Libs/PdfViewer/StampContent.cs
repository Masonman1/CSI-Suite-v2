using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal static class StampContent
{
    internal static (DrawingImage Image, Size Size) Apply(DrawingImage image, Size pageSize)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!(pageSize.Width > 0) || !(pageSize.Height > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        var page = new Rect(pageSize);
        if (!TryInk(image, pageSize, out var ink, out var opaque))
        {
            return (image, pageSize);
        }

        if (opaque)
        {
            return (image, pageSize);
        }

        var crop = Fit(Pad(ink), page, Minimum());
        if (crop.Width >= pageSize.Width && crop.Height >= pageSize.Height)
        {
            return (image, pageSize);
        }

        return (Crop(image, pageSize, crop), crop.Size);
    }

    private static bool TryInk(DrawingImage image, Size pageSize, out Rect ink, out bool opaque)
    {
        var pixelWidth = Math.Max(1, (int)Math.Ceiling(pageSize.Width));
        var pixelHeight = Math.Max(1, (int)Math.Ceiling(pageSize.Height));
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(image, new Rect(pageSize));
        }

        var bitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, PdfUnits.DipPerInch, PdfUnits.DipPerInch, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var stride = pixelWidth * 4;
        var pixels = new byte[stride * pixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);

        var found = false;
        opaque = true;
        var minX = pixelWidth;
        var minY = pixelHeight;
        var maxX = 0;
        var maxY = 0;
        for (var y = 0; y < pixelHeight; y++)
        {
            var row = y * stride;
            for (var x = 0; x < pixelWidth; x++)
            {
                var alpha = pixels[row + (x * 4) + 3];
                if (alpha != 255)
                {
                    opaque = false;
                }

                if (alpha == 0)
                {
                    continue;
                }

                found = true;
                if (x < minX)
                {
                    minX = x;
                }

                if (y < minY)
                {
                    minY = y;
                }

                if (x > maxX)
                {
                    maxX = x;
                }

                if (y > maxY)
                {
                    maxY = y;
                }
            }
        }

        ink = found
            ? new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1)
            : Rect.Empty;
        if (found)
        {
            ink.Intersect(new Rect(pageSize));
            found = !ink.IsEmpty && ink.Width > 0 && ink.Height > 0;
        }

        return found;
    }

    private static Rect Pad(Rect ink)
    {
        var padX = Margin(ink.Width);
        var padY = Margin(ink.Height);
        return new Rect(ink.X - padX, ink.Y - padY, ink.Width + (padX * 2), ink.Height + (padY * 2));
    }

    private static double Margin(double content)
    {
        var fraction = OverlayResources.Get<double>(OverlayResources.StampPadFractionKey);
        var inches = OverlayResources.Get<double>(OverlayResources.StampPadInchesKey);
        return Math.Max(content * fraction, inches * PdfUnits.DipPerInch);
    }

    private static double Minimum()
    {
        return OverlayResources.Get<double>(OverlayResources.HandleSizeKey) * 2;
    }

    private static Rect Fit(Rect padded, Rect page, double minimum)
    {
        var width = Math.Min(page.Width, Math.Max(padded.Width, minimum));
        var height = Math.Min(page.Height, Math.Max(padded.Height, minimum));
        var x = padded.X + ((padded.Width - width) / 2);
        var y = padded.Y + ((padded.Height - height) / 2);
        var maxX = page.Right - width;
        var maxY = page.Bottom - height;
        x = Math.Clamp(x, page.Left, Math.Max(page.Left, maxX));
        y = Math.Clamp(y, page.Top, Math.Max(page.Top, maxY));
        return new Rect(x, y, width, height);
    }

    private static DrawingImage Crop(DrawingImage source, Size page, Rect crop)
    {
        var clip = new RectangleGeometry(crop);
        clip.Freeze();
        var clipped = new DrawingGroup { ClipGeometry = clip };
        using (var context = clipped.Open())
        {
            context.DrawImage(source, new Rect(page));
        }

        if (clipped.CanFreeze)
        {
            clipped.Freeze();
        }

        var shift = new TranslateTransform(-crop.X, -crop.Y);
        shift.Freeze();
        var moved = new DrawingGroup { Transform = shift };
        using (var context = moved.Open())
        {
            context.DrawDrawing(clipped);
        }

        if (moved.CanFreeze)
        {
            moved.Freeze();
        }

        var area = new RectangleGeometry(new Rect(crop.Size));
        area.Freeze();
        var frame = new GeometryDrawing(null, null, area);
        if (frame.CanFreeze)
        {
            frame.Freeze();
        }

        var result = new DrawingGroup();
        using (var context = result.Open())
        {
            context.DrawDrawing(frame);
            context.DrawDrawing(moved);
        }

        if (result.CanFreeze)
        {
            result.Freeze();
        }

        var image = new DrawingImage(result);
        if (image.CanFreeze)
        {
            image.Freeze();
        }

        return image;
    }
}
