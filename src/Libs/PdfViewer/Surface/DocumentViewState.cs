using System.Windows;

namespace PdfViewer;

internal sealed class DocumentViewState
{
    private readonly Dictionary<int, PageViewState> _pages = [];

    public int Page { get; private set; }

    public double Zoom { get; private set; }

    public Point Center { get; private set; }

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

    public void Clear()
    {
        _pages.Clear();
        Page = 0;
        Zoom = 0;
        Center = default;
    }
}
