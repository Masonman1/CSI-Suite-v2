using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal static class PageThumb
{
    public static BitmapSource FromDrawing(Drawing drawing, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var bounds = drawing.Bounds;
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0 || width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        var scale = Math.Min(width / bounds.Width, height / bounds.Height);
        var pixelWidth = Math.Max(1, (int)Math.Ceiling(bounds.Width * scale));
        var pixelHeight = Math.Max(1, (int)Math.Ceiling(bounds.Height * scale));
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            var transform = new TransformGroup();
            transform.Children.Add(new TranslateTransform(-bounds.X, -bounds.Y));
            transform.Children.Add(new ScaleTransform(scale, scale));
            context.PushTransform(transform);
            context.DrawDrawing(drawing);
        }

        var bitmap = new RenderTargetBitmap(
            pixelWidth,
            pixelHeight,
            PdfUnits.DipPerInch,
            PdfUnits.DipPerInch,
            PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }
}
