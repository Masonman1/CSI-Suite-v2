using System.IO;
using System.Runtime.InteropServices;
using PDFiumCore;

namespace PdfViewer;

internal readonly record struct PdfPageImage(int Width, int Height, byte[] Pixels);

internal sealed class PdfPageRenderer : IDisposable
{
    private const ulong White = 0xFFFFFFFF;

    private FpdfDocumentT? _document;
    private GCHandle _bufferPin;
    private bool _disposed;

    public int PageCount { get; private set; }

    public IReadOnlyList<PdfBookmark> Bookmarks { get; private set; } = Array.Empty<PdfBookmark>();

    public void Load(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(path);
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path is required.", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("PDF file was not found.", path);
        }

        CloseDocument();
        PdfLibrary.EnsureInitialized();

        var bytes = File.ReadAllBytes(path);
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        var transferred = false;
        try
        {
            var document = fpdfview.FPDF_LoadMemDocument(pin.AddrOfPinnedObject(), bytes.Length, null);
            if (document is null)
            {
                throw new InvalidDataException(
                    $"The file is not a readable PDF (PDFium error {fpdfview.FPDF_GetLastError()}).");
            }

            var read = false;
            IReadOnlyList<PdfBookmark> bookmarks = Array.Empty<PdfBookmark>();
            try
            {
                bookmarks = PdfOutline.Read(document);
                read = true;
            }
            finally
            {
                if (!read)
                {
                    fpdfview.FPDF_CloseDocument(document);
                }
            }

            _document = document;
            _bufferPin = pin;
            PageCount = fpdfview.FPDF_GetPageCount(document);
            Bookmarks = bookmarks;
            transferred = true;
        }
        finally
        {
            if (!transferred)
            {
                pin.Free();
            }
        }
    }

    public PdfPageImage Render(int currentPage, double zoom)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_document is null)
        {
            throw new InvalidOperationException("No document is open.");
        }

        if (currentPage < 1 || currentPage > PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(currentPage));
        }

        var page = fpdfview.FPDF_LoadPage(_document, currentPage - 1);
        if (page is null)
        {
            throw new InvalidDataException(
                $"Page {currentPage} could not be loaded (PDFium error {fpdfview.FPDF_GetLastError()}).");
        }

        FpdfBitmapT? bitmap = null;
        try
        {
            var widthPoints = fpdfview.FPDF_GetPageWidthF(page);
            var heightPoints = fpdfview.FPDF_GetPageHeightF(page);
            var width = Pixels(widthPoints, zoom);
            var height = Pixels(heightPoints, zoom);

            bitmap = fpdfview.FPDFBitmapCreateEx(
                width,
                height,
                (int)FPDFBitmapFormat.BGRA,
                IntPtr.Zero,
                0);
            if (bitmap is null)
            {
                throw new InvalidOperationException("PDFium could not allocate a page bitmap.");
            }

            fpdfview.FPDFBitmapFillRect(bitmap, 0, 0, width, height, White);
            fpdfview.FPDF_RenderPageBitmap(
                bitmap,
                page,
                0,
                0,
                width,
                height,
                0,
                (int)RenderFlags.OptimizeTextForLcd);

            return new PdfPageImage(width, height, CopyPixels(bitmap, width, height));
        }
        finally
        {
            if (bitmap is not null)
            {
                fpdfview.FPDFBitmapDestroy(bitmap);
            }

            fpdfview.FPDF_ClosePage(page);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        CloseDocument();
    }

    private void CloseDocument()
    {
        if (_document is not null)
        {
            fpdfview.FPDF_CloseDocument(_document);
            _document = null;
        }

        if (_bufferPin.IsAllocated)
        {
            _bufferPin.Free();
        }

        PageCount = 0;
        Bookmarks = Array.Empty<PdfBookmark>();
    }

    internal byte[] CopyDocument()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_bufferPin.IsAllocated || _bufferPin.Target is not byte[] bytes)
        {
            throw new InvalidOperationException("No document is open.");
        }

        return bytes.ToArray();
    }

    private static int Pixels(float points, double zoom)
    {
        return Math.Max(1, (int)Math.Ceiling(points / PdfLibrary.PointsPerInch * PdfLibrary.DipPerInch * zoom));
    }

    private static byte[] CopyPixels(FpdfBitmapT bitmap, int width, int height)
    {
        var stride = fpdfview.FPDFBitmapGetStride(bitmap);
        var source = fpdfview.FPDFBitmapGetBuffer(bitmap);
        var rowBytes = width * 4;
        if (source == IntPtr.Zero || stride < rowBytes)
        {
            throw new InvalidOperationException("PDFium returned an unreadable page bitmap.");
        }

        var pixels = new byte[rowBytes * height];
        for (var y = 0; y < height; y++)
        {
            Marshal.Copy(source + (y * stride), pixels, y * rowBytes, rowBytes);
        }

        return pixels;
    }
}
