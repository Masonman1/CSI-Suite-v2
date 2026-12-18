using System.IO;
using System.Windows;

namespace PdfViewer;

internal sealed class DocumentSession : IDisposable
{
    private readonly Dictionary<int, PageSurface> _pages = [];
    private readonly MarkupLayer _markup = new();
    private readonly VectorPage _vector = new();
    private string? _path;
    private bool _disposed;

    public string? Path => _path;

    public int PageCount => _pages.Count;

    public IReadOnlyDictionary<int, PageSurface> Pages => _pages;

    public IReadOnlyList<PdfBookmark> Bookmarks { get; private set; } = [];

    public MarkupLayer Markup => _markup;

    public IReadOnlyList<PageFragment> Fragments(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_path is null || page < 1 || page > _pages.Count)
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

    public PageSurface Page(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_pages.TryGetValue(page, out var surface))
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        return surface;
    }

    public void Load(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _pages.Clear();
        _markup.Clear();
        Bookmarks = [];
        _path = null;

        var pdf = File.ReadAllBytes(path);
        IReadOnlyList<PdfBookmark> bookmarks;
        using (var renderer = new PdfPageRenderer())
        {
            renderer.Load(path);
            bookmarks = renderer.Bookmarks;
        }

        _vector.Open(pdf);
        _path = path;
        Bookmarks = bookmarks;
        var document = _vector.Document;
        for (var number = 1; number <= document.PageCount; number++)
        {
            var surface = number == 1 ? new PageSurface(_markup) : new PageSurface();
            _pages.Add(number, surface);
        }

        if (document.PageCount > 0)
        {
            RenderPage(1);
        }

        Place(SurfaceMarkupFile.Read(pdf));
    }

    public void EnsureRendered(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var surface = Page(page);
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
        Bookmarks = [];
        _path = null;
        _vector.Dispose();
    }

    private List<PlacedSurfaceMarkup> Capture()
    {
        var markups = new List<PlacedSurfaceMarkup>();
        for (var page = 1; page <= _pages.Count; page++)
        {
            foreach (var item in _pages[page].Layer.Items)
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
            if (placed.Page > _pages.Count)
            {
                throw new InvalidDataException("The saved markup is invalid.");
            }
        }

        var dirty = new HashSet<int>();
        foreach (var placed in markups)
        {
            _pages[placed.Page].Layer.Add(placed.Markup);
            dirty.Add(placed.Page);
        }

        foreach (var page in dirty)
        {
            _pages[page].Layer.Rebuild();
        }
    }
}
