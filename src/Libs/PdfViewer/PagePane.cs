using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace PdfViewer;

internal sealed class PagePane : IDisposable
{
    private readonly Action<PagePane, double> _setZoom;
    private readonly Action<PagePane, int> _showPage;

    public PagePane(
        ScrollViewer viewport,
        Image pageImage,
        Dispatcher dispatcher,
        Action<PagePane, double> setZoom,
        Action<PagePane, int> showPage)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        ArgumentNullException.ThrowIfNull(pageImage);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(setZoom);
        ArgumentNullException.ThrowIfNull(showPage);
        Viewport = viewport;
        PageImage = pageImage;
        _setZoom = setZoom;
        _showPage = showPage;
        Scale = new PageImageScale();
        Ready = new PageRenderReady();
        Detail = new PageDetailRender(dispatcher);
    }

    public ScrollViewer Viewport { get; }

    public Image PageImage { get; }

    public PageImageScale Scale { get; }

    public PageRenderReady Ready { get; }

    public PageDetailRender Detail { get; }

    public PendingOffset Offsets { get; } = new();

    public ViewHistory History { get; } = new();

    public int Page { get; private set; }

    public double Zoom { get; private set; } = 1;

    public int ShowDepth { get; set; }

    public int LayoutDepth { get; set; }

    public bool PaintPending { get; set; }

    public bool Continuous { get; private set; }

    public ViewState View => new(Page, Zoom, HorizontalOffset, VerticalOffset);

    public double HorizontalOffset => Viewport.HorizontalOffset;

    public double VerticalOffset => Viewport.VerticalOffset;

    public double ScrollableHeight => Viewport.ScrollableHeight;

    public Point ScrollPosition => new(HorizontalOffset, VerticalOffset);

    public void SetPage(int page)
    {
        Page = page;
    }

    public void SetZoom(double zoom)
    {
        Zoom = zoom;
    }

    public int FirstPage() => 1;

    public int PreviousPage() => Page - 1;

    public int NextPage() => Page + 1;

    public int LastPage(int pageCount) => pageCount;

    public void ToggleContinuous()
    {
        Continuous = !Continuous;
    }

    public void DisableContinuous()
    {
        Continuous = false;
    }

    public void CopyContinuousFrom(PagePane source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Continuous = source.Continuous;
    }

    public void ScrollTo(double horizontal, double vertical)
    {
        Viewport.ScrollToHorizontalOffset(horizontal);
        Viewport.ScrollToVerticalOffset(vertical);
    }

    public void ScrollVertical(double offset)
    {
        Viewport.ScrollToVerticalOffset(offset);
    }

    public void Travel(bool back, int pageCount)
    {
        if (Page < 1 || !History.TryTravel(back, View, out var target))
        {
            return;
        }

        Restore(target, pageCount);
    }

    public void Restore(ViewState view, int pageCount)
    {
        History.Without(() =>
        {
            var pageChanges = view.Page != Page && view.Page >= 1 && view.Page <= pageCount;
            if (!double.IsNaN(view.Zoom) && view.Zoom != Zoom)
            {
                _setZoom(this, view.Zoom);
            }

            if (pageChanges)
            {
                Offsets.Queue(view.HorizontalOffset, view.VerticalOffset, true, false);
                _showPage(this, view.Page);
                return;
            }

            Viewport.UpdateLayout();
            ScrollTo(view.HorizontalOffset, view.VerticalOffset);
        });
    }

    public void ReleaseCapture()
    {
        if (Viewport.IsMouseCaptured)
        {
            Viewport.ReleaseMouseCapture();
        }
    }

    public void Dispose()
    {
        Detail.Dispose();
        Scale.Dispose();
    }
}
