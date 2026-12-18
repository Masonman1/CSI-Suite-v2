namespace PdfViewer;

internal sealed class DocumentSession : IDisposable
{
    private readonly Dictionary<int, PageSurface> _pages = [];
    private readonly MarkupLayer _markup = new();
    private readonly VectorPage _vector = new();
    private string? _path;
    private bool _disposed;

    public string? Path => _path;

    public IReadOnlyDictionary<int, PageSurface> Pages => _pages;

    public IReadOnlyList<PdfBookmark> Bookmarks { get; private set; } = [];

    public MarkupLayer Markup => _markup;

    public void Load(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _pages.Clear();
        Bookmarks = [];
        _path = null;

        IReadOnlyList<PdfBookmark> bookmarks;
        using (var renderer = new PdfPageRenderer())
        {
            renderer.Load(path);
            bookmarks = renderer.Bookmarks;
        }

        _vector.Open(path);
        _path = path;
        Bookmarks = bookmarks;
        var document = _vector.Document;
        for (var number = 1; number <= document.PageCount; number++)
        {
            var page = document.GetPage(number - 1) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
            var surface = new PageSurface(_markup);
            surface.Render(page);
            _pages.Add(number, surface);
        }
    }

    public void Save()
    {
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
}
