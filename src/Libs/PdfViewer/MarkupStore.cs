namespace PdfViewer;

internal sealed class MarkupStore
{
    private static readonly IReadOnlyList<PdfMarkup> EmptyStrokes = Array.Empty<PdfMarkup>();
    private static readonly IReadOnlyList<TextMarkup> EmptyText = Array.Empty<TextMarkup>();
    private static readonly IReadOnlyList<StampMarkup> EmptyStamps = Array.Empty<StampMarkup>();

    private readonly Dictionary<int, List<PdfMarkup>> _pages = new();
    private readonly Dictionary<int, List<TextMarkup>> _text = new();
    private readonly Dictionary<int, List<StampMarkup>> _stamps = new();

    public void Add(PdfMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        AddPage(_pages, markup.Page, markup);
    }

    public void Add(TextMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        AddPage(_text, markup.Page, markup);
    }

    public void Add(StampMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        AddPage(_stamps, markup.Page, markup);
    }

    public void Replace(PdfMarkup current, PdfMarkup updated)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(updated);
        if (current.Page != updated.Page)
        {
            throw new ArgumentException("A markup stays on its page.", nameof(updated));
        }

        if (!_pages.TryGetValue(current.Page, out var page))
        {
            throw new ArgumentException("Markup is not stored.", nameof(current));
        }

        var index = page.IndexOf(current);
        if (index < 0)
        {
            throw new ArgumentException("Markup is not stored.", nameof(current));
        }

        page[index] = updated;
    }

    public void Remove(PdfMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (!_pages.TryGetValue(markup.Page, out var page))
        {
            throw new ArgumentException("Markup is not stored.", nameof(markup));
        }

        var index = page.IndexOf(markup);
        if (index < 0)
        {
            throw new ArgumentException("Markup is not stored.", nameof(markup));
        }

        page.RemoveAt(index);
    }

    public void Replace(TextMarkup current, TextMarkup updated)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(updated);
        if (current.Page != updated.Page)
        {
            throw new ArgumentException("A markup stays on its page.", nameof(updated));
        }

        if (!_text.TryGetValue(current.Page, out var page))
        {
            throw new ArgumentException("Markup is not stored.", nameof(current));
        }

        var index = page.IndexOf(current);
        if (index < 0)
        {
            throw new ArgumentException("Markup is not stored.", nameof(current));
        }

        page[index] = updated;
    }

    public IReadOnlyList<PdfMarkup> ForPage(int page)
    {
        return Page(_pages, page, EmptyStrokes);
    }

    public IReadOnlyList<TextMarkup> TextForPage(int page)
    {
        return Page(_text, page, EmptyText);
    }

    public IReadOnlyList<StampMarkup> StampsForPage(int page)
    {
        return Page(_stamps, page, EmptyStamps);
    }

    public void Clear()
    {
        _pages.Clear();
        _text.Clear();
        _stamps.Clear();
    }

    private static void AddPage<T>(Dictionary<int, List<T>> pages, int page, T markup)
    {
        if (!pages.TryGetValue(page, out var list))
        {
            list = new List<T>();
            pages.Add(page, list);
        }

        list.Add(markup);
    }

    private static IReadOnlyList<T> Page<T>(Dictionary<int, List<T>> pages, int page, IReadOnlyList<T> empty)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        return pages.TryGetValue(page, out var list) ? list.ToArray() : empty;
    }
}
