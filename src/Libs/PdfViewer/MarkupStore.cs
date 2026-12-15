namespace PdfViewer;

internal sealed class MarkupStore
{
    private static readonly IReadOnlyList<PdfMarkup> Empty = Array.Empty<PdfMarkup>();

    private readonly Dictionary<int, List<PdfMarkup>> _pages = new();

    public void Add(PdfMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (!_pages.TryGetValue(markup.Page, out var page))
        {
            page = new List<PdfMarkup>();
            _pages.Add(markup.Page, page);
        }

        page.Add(markup);
    }

    public IReadOnlyList<PdfMarkup> ForPage(int page)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        return _pages.TryGetValue(page, out var markups) ? markups.ToArray() : Empty;
    }

    public void Clear()
    {
        _pages.Clear();
    }
}
