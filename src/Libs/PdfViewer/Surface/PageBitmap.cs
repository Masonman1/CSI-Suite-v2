using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PDFiumCore;

namespace PdfViewer;

internal static class PageBitmap
{
    private static readonly object Gate = new();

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

        lock (Gate)
        {
            using var document = PdfMemDocument.Open(pdf);
            var loaded = fpdfview.FPDF_LoadPage(document.Handle, page - 1);
            if (loaded is null)
            {
                throw new InvalidOperationException(PdfPageRenderer.NoDocument);
            }

            try
            {
                var widthPoints = fpdfview.FPDF_GetPageWidthF(loaded);
                var heightPoints = fpdfview.FPDF_GetPageHeightF(loaded);
                var scale = dpi / PdfUnits.PointsPerInch;
                var pixelWidth = Math.Max(1, (int)Math.Ceiling(widthPoints * scale));
                var pixelHeight = Math.Max(1, (int)Math.Ceiling(heightPoints * scale));
                var bitmap = fpdfview.FPDFBitmapCreate(pixelWidth, pixelHeight, 1);
                if (bitmap is null)
                {
                    throw new InvalidOperationException("The page bitmap could not be created.");
                }

                try
                {
                    fpdfview.FPDFBitmapFillRect(bitmap, 0, 0, pixelWidth, pixelHeight, 0xFFFFFFFF);
                    fpdfview.FPDF_RenderPageBitmap(bitmap, loaded, 0, 0, pixelWidth, pixelHeight, 0, 0);
                    var stride = fpdfview.FPDFBitmapGetStride(bitmap);
                    var buffer = fpdfview.FPDFBitmapGetBuffer(bitmap);
                    var pixels = new byte[stride * pixelHeight];
                    Marshal.Copy(buffer, pixels, 0, pixels.Length);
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
                    return (image, new Size(PdfUnits.ToDips(widthPoints), PdfUnits.ToDips(heightPoints)));
                }
                finally
                {
                    fpdfview.FPDFBitmapDestroy(bitmap);
                }
            }
            finally
            {
                fpdfview.FPDF_ClosePage(loaded);
            }
        }
    }
}
