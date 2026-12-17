namespace PdfViewer;

internal sealed class MarkupStore
{
    private static readonly IReadOnlyList<PdfMarkup> EmptyStrokes = Array.Empty<PdfMarkup>();
    private static readonly IReadOnlyList<TextMarkup> EmptyText = Array.Empty<TextMarkup>();
    private static readonly IReadOnlyList<StampMarkup> EmptyStamps = Array.Empty<StampMarkup>();
    private static readonly IReadOnlyList<CalloutMarkup> EmptyCallouts = Array.Empty<CalloutMarkup>();
    private static readonly IReadOnlyList<CloudMarkup> EmptyClouds = Array.Empty<CloudMarkup>();

    private readonly Dictionary<int, List<PdfMarkup>> _pages = new();
    private readonly Dictionary<int, List<TextMarkup>> _text = new();
    private readonly Dictionary<int, List<StampMarkup>> _stamps = new();
    private readonly Dictionary<int, List<CalloutMarkup>> _callouts = new();
    private readonly Dictionary<int, List<CloudMarkup>> _clouds = new();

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

    public void Add(CalloutMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        AddPage(_callouts, markup.Page, markup);
    }

    public void Add(CloudMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        AddPage(_clouds, markup.Page, markup);
    }

    public void Replace(PdfMarkup current, PdfMarkup updated)
    {
        ReplacePage(_pages, current, updated, current.Page, updated.Page);
    }

    public void Remove(PdfMarkup markup)
    {
        RemovePage(_pages, markup, markup.Page);
    }

    public void Replace(CalloutMarkup current, CalloutMarkup updated)
    {
        ReplacePage(_callouts, current, updated, current.Page, updated.Page);
    }

    public void Remove(CalloutMarkup markup)
    {
        RemovePage(_callouts, markup, markup.Page);
    }

    public void Replace(CloudMarkup current, CloudMarkup updated)
    {
        ReplacePage(_clouds, current, updated, current.Page, updated.Page);
    }

    public void Remove(CloudMarkup markup)
    {
        RemovePage(_clouds, markup, markup.Page);
    }

    public void Replace(TextMarkup current, TextMarkup updated)
    {
        ReplacePage(_text, current, updated, current.Page, updated.Page);
    }

    public void Remove(TextMarkup markup)
    {
        RemovePage(_text, markup, markup.Page);
    }

    public void Replace(StampMarkup current, StampMarkup updated)
    {
        ReplacePage(_stamps, current, updated, current.Page, updated.Page);
    }

    public void Remove(StampMarkup markup)
    {
        RemovePage(_stamps, markup, markup.Page);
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

    public IReadOnlyList<CalloutMarkup> CalloutsForPage(int page)
    {
        return Page(_callouts, page, EmptyCallouts);
    }

    public IReadOnlyList<CloudMarkup> CloudsForPage(int page)
    {
        return Page(_clouds, page, EmptyClouds);
    }

    public void Clear()
    {
        _pages.Clear();
        _text.Clear();
        _stamps.Clear();
        _callouts.Clear();
        _clouds.Clear();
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

    private static void ReplacePage<T>(Dictionary<int, List<T>> pages, T current, T updated, int currentPage, int updatedPage)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(updated);
        if (currentPage != updatedPage)
        {
            throw new ArgumentException("A markup stays on its page.", nameof(updated));
        }

        if (!pages.TryGetValue(currentPage, out var page))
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

    private static void RemovePage<T>(Dictionary<int, List<T>> pages, T markup, int page)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (!pages.TryGetValue(page, out var list))
        {
            throw new ArgumentException("Markup is not stored.", nameof(markup));
        }

        var index = list.IndexOf(markup);
        if (index < 0)
        {
            throw new ArgumentException("Markup is not stored.", nameof(markup));
        }

        list.RemoveAt(index);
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
