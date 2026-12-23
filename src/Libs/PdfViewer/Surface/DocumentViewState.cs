using System.Windows;

namespace PdfViewer;

internal sealed class DocumentViewState
{
    private readonly Dictionary<int, PageViewState> _pages = [];

    public int Page { get; private set; }

    public double Zoom { get; private set; }

    public Point Center { get; private set; }

    public DocumentViewMode Mode { get; private set; }

    public double Offset { get; private set; }

    public int AnchorPage { get; private set; }

    public double AnchorOffset { get; private set; }

    public bool TryGet(int page, out PageViewState state)
    {
        return _pages.TryGetValue(page, out state);
    }

    public void Write(PageViewState state)
    {
        Page = state.Page;
        Zoom = state.Scale;
        Center = state.Center;
        _pages[state.Page] = state;
    }

    public void Show(int page)
    {
        Page = page;
    }

    public void SetMode(DocumentViewMode mode)
    {
        Mode = mode;
    }

    public void WriteContinuous(int page, double zoom, double offset, int anchorPage, double anchorOffset)
    {
        Page = page;
        Zoom = zoom;
        Offset = offset;
        AnchorPage = anchorPage;
        AnchorOffset = anchorOffset;
        Mode = DocumentViewMode.Continuous;
    }

    public IReadOnlyList<PageViewState> Snapshot()
    {
        var pages = new PageViewState[_pages.Count];
        var index = 0;
        foreach (var pair in _pages)
        {
            pages[index] = pair.Value;
            index++;
        }

        return pages;
    }

    public void Load(
        int page,
        double zoom,
        Point center,
        IReadOnlyList<PageViewState> pages,
        DocumentViewMode mode = DocumentViewMode.SinglePage,
        double offset = 0,
        int anchorPage = 0,
        double anchorOffset = 0)
    {
        ArgumentNullException.ThrowIfNull(pages);
        Clear();
        foreach (var state in pages)
        {
            _pages[state.Page] = state;
        }

        Page = page;
        Zoom = zoom;
        Center = center;
        Mode = mode;
        Offset = offset;
        AnchorPage = anchorPage;
        AnchorOffset = anchorOffset;
    }

    public void Clear()
    {
        _pages.Clear();
        Page = 0;
        Zoom = 0;
        Center = default;
        Mode = DocumentViewMode.SinglePage;
        Offset = 0;
        AnchorPage = 0;
        AnchorOffset = 0;
    }
}
