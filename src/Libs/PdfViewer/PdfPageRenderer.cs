using System.IO;
using System.Runtime.InteropServices;
using PDFiumCore;

namespace PdfViewer;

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
        using var work = Begin(currentPage, zoom, slice: false, clip: null);
        return Finish(work);
    }

    public PdfPageImage Render(int currentPage, double zoom, PdfPageClip clip)
    {
        using var work = Begin(currentPage, zoom, slice: false, clip);
        return Finish(work);
    }

    internal PdfPageSize PageDipSize(int currentPage)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var page = LoadPage(currentPage);
        try
        {
            return new PdfPageSize(PdfUnits.ToDips(fpdfview.FPDF_GetPageWidthF(page)), PdfUnits.ToDips(fpdfview.FPDF_GetPageHeightF(page)));
        }
        finally
        {
            fpdfview.FPDF_ClosePage(page);
        }
    }

    internal PdfPageRenderWork Begin(int currentPage, double zoom, bool slice, PdfPageClip? clip)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var page = LoadPage(currentPage);
        FpdfBitmapT? bitmap = null;
        IFSDK_PAUSE? pause = null;
        var transferred = false;
        try
        {
            var pageWidth = PdfUnits.ToDips(fpdfview.FPDF_GetPageWidthF(page));
            var pageHeight = PdfUnits.ToDips(fpdfview.FPDF_GetPageHeightF(page));
            var fullWidth = Pixels(pageWidth, zoom);
            var fullHeight = Pixels(pageHeight, zoom);
            var area = clip ?? new PdfPageClip(0, 0, pageWidth, pageHeight);
            var width = Pixels(area.Width, zoom);
            var height = Pixels(area.Height, zoom);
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
            var work = new PdfPageRenderWork(
                page,
                bitmap,
                pause,
                width,
                height,
                -Origin(area.X, zoom),
                -Origin(area.Y, zoom),
                fullWidth,
                fullHeight);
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

    private FpdfPageT LoadPage(int currentPage)
    {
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

        return page;
    }

    private static PdfPageImage Finish(PdfPageRenderWork work)
    {
        while (true)
        {
            if (work.Step(out var image))
            {
                return image;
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

    private static int Pixels(double dips, double zoom)
    {
        return Math.Max(1, (int)Math.Ceiling(dips * zoom));
    }

    private static int Origin(double dips, double zoom)
    {
        return Math.Max(0, (int)Math.Floor(dips * zoom));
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

        ClearPaper(pixels);
        return pixels;
    }

    private static void ClearPaper(byte[] pixels)
    {
        for (var index = 0; index < pixels.Length; index += 4)
        {
            if (pixels[index] == byte.MaxValue
                && pixels[index + 1] == byte.MaxValue
                && pixels[index + 2] == byte.MaxValue)
            {
                pixels[index + 3] = 0;
            }
        }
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
        private readonly int _startX;
        private readonly int _startY;
        private readonly int _sizeX;
        private readonly int _sizeY;
        private bool _started;
        private bool _disposed;

        internal PdfPageRenderWork(
            FpdfPageT page,
            FpdfBitmapT bitmap,
            IFSDK_PAUSE pause,
            int width,
            int height,
            int startX,
            int startY,
            int sizeX,
            int sizeY)
        {
            _page = page;
            _bitmap = bitmap;
            _pause = pause;
            _width = width;
            _height = height;
            _startX = startX;
            _startY = startY;
            _sizeX = sizeX;
            _sizeY = sizeY;
        }

        internal bool Step(out PdfPageImage image)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var status = _started
                ? fpdf_progressive.FPDF_RenderPageContinue(_page, _pause)
                : fpdf_progressive.FPDF_RenderPageBitmapStart(
                    _bitmap,
                    _page,
                    _startX,
                    _startY,
                    _sizeX,
                    _sizeY,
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
