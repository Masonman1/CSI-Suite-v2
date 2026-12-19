using System.IO;
using System.Windows;
using System.Windows.Media;
using PdfLibrary.Document;
using PdfLibrary.Rendering.Wpf;
using PdfLibrary.Structure;

namespace PdfViewer;

internal sealed class VectorPage : IDisposable
{
    internal const double DipScale = PdfUnits.DipPerInch / PdfUnits.PointsPerInch;

    private readonly Dictionary<int, (DrawingImage Image, Size Size)> _pages = new();
    private readonly Dictionary<int, IReadOnlyList<PageFragment>> _fragments = new();
    private PdfDocument? _document;

    internal int FragmentReads { get; private set; }

    internal PdfDocument Document => _document ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);

    public void Open(string path)
    {
        Close();
        _document = PdfDocument.Load(path);
    }

    public void Open(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        Close();
        _document = PdfDocument.Load(new MemoryStream(pdf), leaveOpen: false);
    }

    public bool TryPage(int page, out DrawingImage image, out Size size)
    {
        image = null!;
        size = default;
        if (_document is null || page < 1)
        {
            return false;
        }

        if (_pages.TryGetValue(page, out var cached))
        {
            image = cached.Image;
            size = cached.Size;
            return size.Width > 0 && size.Height > 0;
        }

        var pdfPage = _document.GetPage(page - 1);
        if (pdfPage is null)
        {
            return false;
        }

        var drawing = pdfPage.RenderToDrawing(DipScale);
        var geometry = pdfPage.GetGeometry(DipScale);
        image = drawing.ToPageImage(geometry.PixelWidth, geometry.PixelHeight);
        size = new Size(geometry.PixelWidth, geometry.PixelHeight);
        if (size.Width <= 0 || size.Height <= 0)
        {
            return false;
        }

        _pages[page] = (image, size);
        return true;
    }

    public IReadOnlyList<PageFragment> Fragments(int page)
    {
        if (_document is null || page < 1)
        {
            return Array.Empty<PageFragment>();
        }

        if (_fragments.TryGetValue(page, out var cached))
        {
            return cached;
        }

        FragmentReads++;
        var read = PageFragments.Read(_document.GetPage(page - 1));
        _fragments[page] = read;
        return read;
    }

    public void Dispose()
    {
        Close();
    }

    private void Close()
    {
        _pages.Clear();
        _fragments.Clear();
        FragmentReads = 0;
        _document?.Dispose();
        _document = null;
    }
}
