using System.IO;
using System.Runtime.InteropServices;
using PDFiumCore;

namespace PdfViewer;

internal readonly record struct PdfPageImage(int Width, int Height, byte[] Pixels);

internal sealed class PdfPageRenderer : IDisposable
{
    internal const string NoDocument = "No document is open.";

    private const ulong White = 0xFFFFFFFF;

    private PdfMemDocument? _document;
    private bool _disposed;

    public int PageCount { get; private set; }

    public IReadOnlyList<PdfBookmark> Bookmarks { get; private set; } = Array.Empty<PdfBookmark>();

    public void Load(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        CloseDocument();
        var opened = PdfMemDocument.Open(path);
        var transferred = false;
        try
        {
            var bookmarks = PdfOutline.Read(opened.Handle);
            _document = opened;
            transferred = true;
            PageCount = fpdfview.FPDF_GetPageCount(opened.Handle);
            Bookmarks = bookmarks;
        }
        finally
        {
            if (!transferred)
            {
                opened.Dispose();
            }
        }
    }

    public PdfPageImage Render(int currentPage, double zoom)
    {
        using var work = Begin(currentPage, zoom, slice: false);
        while (true)
        {
            if (work.Step(out var image))
            {
                return image;
            }
        }
    }

    internal PdfPageRenderWork Begin(int currentPage, double zoom, bool slice)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_document is null)
        {
            throw new InvalidOperationException(NoDocument);
        }

        if (currentPage < 1 || currentPage > PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(currentPage));
        }

        var page = fpdfview.FPDF_LoadPage(_document.Handle, currentPage - 1);
        if (page is null)
        {
            throw new InvalidDataException(
                $"Page {currentPage} could not be loaded (PDFium error {fpdfview.FPDF_GetLastError()}).");
        }

        FpdfBitmapT? bitmap = null;
        IFSDK_PAUSE? pause = null;
        var transferred = false;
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
            pause = new IFSDK_PAUSE { Version = 1 };
            pause.NeedToPauseNow = slice ? static _ => 1 : static _ => 0;
            var work = new PdfPageRenderWork(page, bitmap, pause, width, height);
            transferred = true;
            return work;
        }
        finally
        {
            if (!transferred)
            {
                pause?.Dispose();
                if (bitmap is not null)
                {
                    fpdfview.FPDFBitmapDestroy(bitmap);
                }

                fpdfview.FPDF_ClosePage(page);
            }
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
            _document.Dispose();
            _document = null;
        }

        PageCount = 0;
        Bookmarks = Array.Empty<PdfBookmark>();
    }

    internal byte[] CopyDocument()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_document is null)
        {
            throw new InvalidOperationException(NoDocument);
        }

        return _document.Bytes.ToArray();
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

    internal sealed class PdfPageRenderWork : IDisposable
    {
        // fpdf_progressive.h
        private const int ToBeContinued = 1;
        private const int Done = 2;

        private readonly FpdfPageT _page;
        private readonly FpdfBitmapT _bitmap;
        private readonly IFSDK_PAUSE _pause;
        private readonly int _width;
        private readonly int _height;
        private bool _started;
        private bool _disposed;

        internal PdfPageRenderWork(FpdfPageT page, FpdfBitmapT bitmap, IFSDK_PAUSE pause, int width, int height)
        {
            _page = page;
            _bitmap = bitmap;
            _pause = pause;
            _width = width;
            _height = height;
        }

        internal bool Step(out PdfPageImage image)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var status = _started
                ? fpdf_progressive.FPDF_RenderPageContinue(_page, _pause)
                : fpdf_progressive.FPDF_RenderPageBitmapStart(
                    _bitmap,
                    _page,
                    0,
                    0,
                    _width,
                    _height,
                    0,
                    (int)RenderFlags.OptimizeTextForLcd,
                    _pause);
            _started = true;
            if (status == ToBeContinued)
            {
                image = default;
                return false;
            }

            if (status == Done)
            {
                image = new PdfPageImage(_width, _height, CopyPixels(_bitmap, _width, _height));
                return true;
            }

            throw new InvalidOperationException(
                $"PDFium could not render the page (status {status}, error {fpdfview.FPDF_GetLastError()}).");
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_started)
            {
                fpdf_progressive.FPDF_RenderPageClose(_page);
            }

            fpdfview.FPDFBitmapDestroy(_bitmap);
            fpdfview.FPDF_ClosePage(_page);
            _pause.Dispose();
        }
    }
}
