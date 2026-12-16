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
        var next = pane.Viewport.VerticalOffset + (delta > 0 ? -ScrollStep : ScrollStep);
        var limit = pane.Viewport.ScrollableHeight;
        if (next < 0)
        {
            if (pane.Page <= 1)
            {
                pane.Viewport.ScrollToVerticalOffset(0);
                return;
            }

            pane.HasPendingOffset = true;
            pane.ApplyHorizontal = false;
            pane.PendingVerticalFromBottom = true;
            pane.PendingVertical = -next;
            _goToPage(pane, pane.Page - 1);
            return;
        }

        if (next > limit)
        {
            if (pane.Page >= _pageCount())
            {
                pane.Viewport.ScrollToVerticalOffset(limit);
                return;
            }

            pane.HasPendingOffset = true;
            pane.ApplyHorizontal = false;
            pane.PendingVerticalFromBottom = false;
            pane.PendingVertical = next - limit;
            _goToPage(pane, pane.Page + 1);
            return;
        }

        pane.Viewport.ScrollToVerticalOffset(next);
    }
}
