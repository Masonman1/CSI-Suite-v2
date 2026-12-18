namespace PdfViewer;

internal sealed class DocumentSession
{
    private readonly Dictionary<int, PageSurface> _pages = [];
    private readonly MarkupLayer _markup = new();
    private string? _path;

    public string? Path => _path;

    public IReadOnlyDictionary<int, PageSurface> Pages => _pages;

    public IReadOnlyList<PdfBookmark> Bookmarks { get; private set; } = [];

    public MarkupLayer Markup => _markup;

    public void Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
        _pages.Clear();
        Bookmarks = [];
    }

    public void Save()
    {
    }
}
