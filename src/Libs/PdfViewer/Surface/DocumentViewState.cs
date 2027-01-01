using System.Windows;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal sealed class DocumentViewState
{
    private readonly Dictionary<int, PageViewState> _pages = [];

    public Position Position { get; private set; }

    public int Page => Position.Mode == DocumentViewMode.Continuous
        ? Position.AnchorPage
        : Position.Page;

    public double Zoom => Position.Zoom;

    public Point Center => Position.Center;

    public DocumentViewMode Mode => Position.Mode;

    public bool TryGet(int page, out PageViewState state)
    {
        return _pages.TryGetValue(page, out state);
    }

    public void Write(PageViewState state)
    {
        _pages[state.Page] = state;
    }

    public void SetPosition(Position position)
    {
        Position = position;
    }

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "public surface.")]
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

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "public surface.")]
    public void Load(Position position, IReadOnlyList<PageViewState> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        Clear();
        foreach (var state in pages)
        {
            _pages[state.Page] = state;
        }

        Position = position;
    }

    public void Clear()
    {
        _pages.Clear();
        Position = default;
    }
}
