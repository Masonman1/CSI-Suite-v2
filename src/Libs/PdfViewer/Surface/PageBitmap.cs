using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PDFiumCore;

namespace PdfViewer;

internal static class PageBitmap
{
    private static readonly object Gate = new();
#if DEBUG
    internal static Action<string, double>? StepSink;
#endif

    public static (BitmapSource Image, Size Size) Render(byte[] pdf, int page, double dpi)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (dpi <= 0 || !double.IsFinite(dpi))
        {
            throw new ArgumentOutOfRangeException(nameof(dpi));
        }

        var rendered = RenderCore(pdf, page, dpi, clip: null);
        return (rendered.Image, rendered.Size);
    }

    public static (BitmapSource Image, Size Size, Rect Clip) RenderClip(byte[] pdf, int page, double dpi, Rect clip)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (dpi <= 0 || !double.IsFinite(dpi))
        {
            throw new ArgumentOutOfRangeException(nameof(dpi));
        }

        if (clip.Width <= 0 || clip.Height <= 0 || !double.IsFinite(clip.X) || !double.IsFinite(clip.Y)
            || !double.IsFinite(clip.Width) || !double.IsFinite(clip.Height))
        {
            throw new ArgumentOutOfRangeException(nameof(clip));
        }

        var rendered = RenderCore(pdf, page, dpi, clip);
        return rendered;
    }

    private static (BitmapSource Image, Size Size, Rect Clip) RenderCore(byte[] pdf, int page, double dpi, Rect? clip)
    {
#if DEBUG
        var sink = dpi == BitmapDpi.Default ? StepSink : null;
        var clock = sink is null ? null : Stopwatch.StartNew();
#endif
        lock (Gate)
        {
#if DEBUG
            if (clock is not null)
            {
                clock.Stop();
                sink!("PageBitmap.Gate wait", clock.Elapsed.TotalMilliseconds);
                clock.Restart();
            }
#endif
            using var document = PdfMemDocument.Open(pdf);
#if DEBUG
            if (clock is not null)
            {
                clock.Restart();
            }
#endif
            var loaded = fpdfview.FPDF_LoadPage(document.Handle, page - 1);
#if DEBUG
            if (clock is not null)
            {
                clock.Stop();
                sink!("FPDF_LoadPage", clock.Elapsed.TotalMilliseconds);
                clock.Restart();
            }
#endif
            if (loaded is null)
            {
                throw new InvalidOperationException(PdfPageRenderer.NoDocument);
            }

            try
            {
                var widthPoints = fpdfview.FPDF_GetPageWidthF(loaded);
                var heightPoints = fpdfview.FPDF_GetPageHeightF(loaded);
                var size = new Size(PdfUnits.ToDips(widthPoints), PdfUnits.ToDips(heightPoints));
#if DEBUG
                if (clock is not null)
                {
                    clock.Stop();
                    sink!("page size read", clock.Elapsed.TotalMilliseconds);
                    clock.Restart();
                }
#endif
                var area = clip ?? new Rect(size);
                var scale = dpi / PdfUnits.DipPerInch;
                var fullWidth = Math.Max(1, (int)Math.Ceiling(size.Width * scale));
                var fullHeight = Math.Max(1, (int)Math.Ceiling(size.Height * scale));
                var startX = Math.Max(0, (int)Math.Floor(area.X * scale));
                var startY = Math.Max(0, (int)Math.Floor(area.Y * scale));
                var pixelWidth = Math.Max(1, (int)Math.Ceiling(area.Width * scale));
                var pixelHeight = Math.Max(1, (int)Math.Ceiling(area.Height * scale));
                if (startX + pixelWidth > fullWidth)
                {
                    pixelWidth = Math.Max(1, fullWidth - startX);
                }

                if (startY + pixelHeight > fullHeight)
                {
                    pixelHeight = Math.Max(1, fullHeight - startY);
                }

#if DEBUG
                if (clock is not null)
                {
                    clock.Stop();
                    sink!("bitmap pixel size", clock.Elapsed.TotalMilliseconds);
                    clock.Restart();
                }
#endif
                var bitmap = fpdfview.FPDFBitmapCreate(pixelWidth, pixelHeight, 1);
                if (bitmap is null)
                {
                    throw new InvalidOperationException("The page bitmap could not be created.");
                }

                try
                {
                    fpdfview.FPDFBitmapFillRect(bitmap, 0, 0, pixelWidth, pixelHeight, 0xFFFFFFFF);
#if DEBUG
                    if (clock is not null)
                    {
                        clock.Stop();
                        sink!("FPDFBitmapCreate + FillRect", clock.Elapsed.TotalMilliseconds);
                        clock.Restart();
                    }
#endif
                    fpdfview.FPDF_RenderPageBitmap(bitmap, loaded, -startX, -startY, fullWidth, fullHeight, 0, 0);
#if DEBUG
                    if (clock is not null)
                    {
                        clock.Stop();
                        sink!("FPDF_RenderPageBitmap", clock.Elapsed.TotalMilliseconds);
                        clock.Restart();
                    }
#endif
                    var stride = fpdfview.FPDFBitmapGetStride(bitmap);
                    var buffer = fpdfview.FPDFBitmapGetBuffer(bitmap);
                    var pixels = new byte[stride * pixelHeight];
                    Marshal.Copy(buffer, pixels, 0, pixels.Length);
#if DEBUG
                    if (clock is not null)
                    {
                        clock.Stop();
                        sink!("Marshal.Copy", clock.Elapsed.TotalMilliseconds);
                        clock.Restart();
                    }
#endif
                    var image = BitmapSource.Create(
                        pixelWidth,
                        pixelHeight,
                        dpi,
                        dpi,
                        PixelFormats.Bgra32,
                        null,
                        pixels,
                        stride);
                    image.Freeze();
#if DEBUG
                    if (clock is not null)
                    {
                        clock.Stop();
                        sink!("BitmapSource.Create + Freeze", clock.Elapsed.TotalMilliseconds);
                        clock.Restart();
                    }
#endif
                    var drawn = new Rect(startX / scale, startY / scale, pixelWidth / scale, pixelHeight / scale);
                    return (image, size, drawn);
                }
                finally
                {
                    fpdfview.FPDFBitmapDestroy(bitmap);
#if DEBUG
                    if (clock is not null)
                    {
                        clock.Stop();
                        sink!("FPDFBitmapDestroy", clock.Elapsed.TotalMilliseconds);
                        clock.Restart();
                    }
#endif
                }
            }
            finally
            {
                fpdfview.FPDF_ClosePage(loaded);
#if DEBUG
                if (clock is not null)
                {
                    clock.Stop();
                    sink!("FPDF_ClosePage", clock.Elapsed.TotalMilliseconds);
                    clock.Restart();
                }
#endif
            }
        }
    }
}
