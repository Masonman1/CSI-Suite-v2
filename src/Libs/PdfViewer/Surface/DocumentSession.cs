using System.IO;
using System.Windows;
using System.Windows.Media;
using PdfLibrary.Rendering.Wpf;

namespace PdfViewer;

internal sealed class DocumentSession : IDisposable
{
    private readonly Dictionary<int, PageSurface> _pages = [];
    private readonly Dictionary<int, ImageSource> _thumbs = [];
    private readonly Dictionary<int, List<IMarkup>> _pending = [];
    private readonly MarkupLayer _markup = new();
    private readonly VectorPage _vector = new();
    private string? _path;
    private int _pageCount;
    private bool _disposed;

    public string? Path => _path;

    public int PageCount => _pageCount;

    public IReadOnlyDictionary<int, PageSurface> Pages => _pages;

    public IReadOnlyList<PdfBookmark> Bookmarks { get; private set; } = [];

    public MarkupLayer Markup => _markup;

    internal int FragmentReads => _vector.FragmentReads;

    public IReadOnlyList<PageFragment> Fragments(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_path is null || page < 1 || page > _pageCount)
        {
            return [];
        }

        return _vector.Fragments(page);
    }

    public Size PageSize(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var pdfPage = _vector.Document.GetPage(page - 1) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
        var geometry = pdfPage.GetGeometry(VectorPage.DipScale);
        return new Size(geometry.PixelWidth, geometry.PixelHeight);
    }

    public ImageSource Thumbnail(int page, double width, double height)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_path is null || page < 1 || page > _pageCount || width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (_thumbs.TryGetValue(page, out var cached))
        {
            return cached;
        }

        Drawing drawing;
        if (_pages.TryGetValue(page, out var surface) && surface.IsRendered)
        {
            drawing = surface.Content;
        }
        else
        {
            var pdfPage = _vector.Document.GetPage(page - 1) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
            var geometry = pdfPage.GetGeometry(VectorPage.DipScale);
            var scale = Math.Min(width / geometry.PixelWidth, height / geometry.PixelHeight);
            drawing = pdfPage.RenderToDrawing(VectorPage.DipScale * scale);
        }

        var thumb = PageThumb.FromDrawing(drawing, width, height);
        _thumbs.Add(page, thumb);
        return thumb;
    }

    public PageSurface Page(int page)
    {
        EnsureRendered(page);
        return _pages[page];
    }

    public void Load(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _pages.Clear();
        _thumbs.Clear();
        _pending.Clear();
        _markup.Clear();
        Bookmarks = [];
        _path = null;
        _pageCount = 0;

        var pdf = File.ReadAllBytes(path);
        _vector.Open(pdf);
        _path = path;
        _pageCount = _vector.Document.PageCount;
        Bookmarks = PdfOutline.Read(_vector.Document);
        Place(SurfaceMarkupFile.Read(pdf));
        if (_pageCount > 0)
        {
            EnsureRendered(1);
        }
    }

    public void EnsureRendered(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (page < 1 || page > _pageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (!_pages.TryGetValue(page, out var surface))
        {
            surface = page == 1 ? new PageSurface(_markup) : new PageSurface();
            _pages.Add(page, surface);
            ApplyPending(page, surface);
        }

        if (surface.IsRendered)
        {
            return;
        }

        RenderPage(page);
    }

    public void Save()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (string.IsNullOrWhiteSpace(_path))
        {
            return;
        }

        var written = SurfaceMarkupFile.Write(PdfOutlineWriter.Write(File.ReadAllBytes(_path), Bookmarks), Capture());
        File.WriteAllBytes(_path, written);
        _vector.Open(written);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _pages.Clear();
        _thumbs.Clear();
        _pending.Clear();
        Bookmarks = [];
        _path = null;
        _pageCount = 0;
        _vector.Dispose();
    }

    private List<PlacedSurfaceMarkup> Capture()
    {
        var markups = new List<PlacedSurfaceMarkup>();
        for (var page = 1; page <= _pageCount; page++)
        {
            if (_pages.TryGetValue(page, out var surface))
            {
                foreach (var item in surface.Layer.Items)
                {
                    markups.Add(new PlacedSurfaceMarkup(page, item));
                }

                continue;
            }

            if (!_pending.TryGetValue(page, out var pending))
            {
                continue;
            }

            foreach (var item in pending)
            {
                markups.Add(new PlacedSurfaceMarkup(page, item));
            }
        }

        return markups;
    }

    private void RenderPage(int page)
    {
        var pdfPage = _vector.Document.GetPage(page - 1) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
        _pages[page].Render(pdfPage);
    }

    private void Place(IReadOnlyList<PlacedSurfaceMarkup> markups)
    {
        foreach (var placed in markups)
        {
            if (placed.Page > _pageCount)
            {
                throw new InvalidDataException("The saved markup is invalid.");
            }
        }

        foreach (var placed in markups)
        {
            if (!_pending.TryGetValue(placed.Page, out var items))
            {
                items = [];
                _pending.Add(placed.Page, items);
            }

            items.Add(placed.Markup);
        }
    }

    private void ApplyPending(int page, PageSurface surface)
    {
        if (!_pending.TryGetValue(page, out var items))
        {
            return;
        }

        foreach (var item in items)
        {
            surface.Layer.Add(item);
        }

        surface.Layer.Rebuild();
        _pending.Remove(page);
    }
}
