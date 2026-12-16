using System.Windows.Input;

namespace PdfViewer;

internal sealed class ContinuousScrollTool
{
    private const double ScrollStep = 48;

    private readonly Action<PagePane, int> _goToPage;
    private readonly Func<int> _pageCount;

    public ContinuousScrollTool(Action<PagePane, int> goToPage, Func<int> pageCount)
    {
        ArgumentNullException.ThrowIfNull(goToPage);
        ArgumentNullException.ThrowIfNull(pageCount);
        _goToPage = goToPage;
        _pageCount = pageCount;
    }

    public void OnWheel(PagePane pane, MouseWheelEventArgs e, Action<PagePane, MouseWheelEventArgs> wheelZoom)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(e);
        ArgumentNullException.ThrowIfNull(wheelZoom);
        if (pane.Continuous)
        {
            ScrollPages(pane, e.Delta);
            return;
        }

        wheelZoom(pane, e);
    }

    private void ScrollPages(PagePane pane, int delta)
    {
        var next = pane.VerticalOffset + (delta > 0 ? -ScrollStep : ScrollStep);
        var limit = pane.ScrollableHeight;
        if (next < 0)
        {
            if (pane.Page <= 1)
            {
                pane.ScrollVertical(0);
                return;
            }

            pane.Offsets.Queue(0, -next, false, true);
            _goToPage(pane, pane.Page - 1);
            return;
        }

        if (next > limit)
        {
            if (pane.Page >= _pageCount())
            {
                pane.ScrollVertical(limit);
                return;
            }

            pane.Offsets.Queue(0, next - limit, false, false);
            _goToPage(pane, pane.Page + 1);
            return;
        }

        pane.ScrollVertical(next);
    }
}
