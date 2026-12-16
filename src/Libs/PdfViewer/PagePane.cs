using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace PdfViewer;

internal sealed class PagePane : IDisposable
{
    private readonly ViewHistory _history = new();
    private readonly PendingOffset _offsets = new();
    private Point _panOrigin;
    private double _panStartHorizontal;
    private double _panStartVertical;

    public PagePane(ScrollViewer viewport, Image pageImage, Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        ArgumentNullException.ThrowIfNull(pageImage);
        ArgumentNullException.ThrowIfNull(dispatcher);
        Viewport = viewport;
        PageImage = pageImage;
        Scale = new PageImageScale();
        Ready = new PageRenderReady();
        Detail = new PageDetailRender(dispatcher);
    }

    public ScrollViewer Viewport { get; }

    public Image PageImage { get; }

    public PageImageScale Scale { get; }

    public PageRenderReady Ready { get; }

    public PageDetailRender Detail { get; }

    public int Page { get; private set; }

    public double Zoom { get; private set; } = 1;

    public int ShowDepth { get; set; }

    public int LayoutDepth { get; set; }

    public bool PaintPending { get; set; }

    public bool Continuous { get; private set; }

    public bool Panning { get; private set; }

    public bool HasPendingOffset => _offsets.HasValue;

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

    public void QueueOffset(double horizontal, double vertical, bool applyHorizontal, bool fromBottom)
    {
        _offsets.Queue(horizontal, vertical, applyHorizontal, fromBottom);
    }

    public void ClearPendingOffset()
    {
        _offsets.Clear();
    }

    public void ApplyPendingOffset()
    {
        _offsets.Apply(Viewport);
    }

    public void BeginPan(Point origin)
    {
        Panning = true;
        _panOrigin = origin;
        _panStartHorizontal = HorizontalOffset;
        _panStartVertical = VerticalOffset;
    }

    public void MovePan(Point position)
    {
        var delta = position - _panOrigin;
        ScrollTo(_panStartHorizontal - delta.X, _panStartVertical - delta.Y);
    }

    public void EndPan()
    {
        if (!Panning)
        {
            return;
        }

        var startHorizontal = _panStartHorizontal;
        var startVertical = _panStartVertical;
        Panning = false;
        ReleaseCapture();
        if (HorizontalOffset != startHorizontal || VerticalOffset != startVertical)
        {
            _history.Remember(new ViewState(Page, Zoom, startHorizontal, startVertical));
        }
    }

    public void RememberCurrent()
    {
        _history.Remember(Capture());
    }

    public void ClearHistory()
    {
        _history.Clear();
    }

    public void Travel(bool back, int pageCount, Action<PagePane, int> showPage, Action<PagePane, double> setZoom)
    {
        ArgumentNullException.ThrowIfNull(showPage);
        ArgumentNullException.ThrowIfNull(setZoom);
        if (Page < 1 || !_history.TryTravel(back, Capture(), out var target))
        {
            return;
        }

        Restore(target, pageCount, showPage, setZoom);
    }

    public void Restore(ViewState view, int pageCount, Action<PagePane, int> showPage, Action<PagePane, double> setZoom)
    {
        ArgumentNullException.ThrowIfNull(showPage);
        ArgumentNullException.ThrowIfNull(setZoom);
        _history.Without(() =>
        {
            var pageChanges = view.Page != Page && view.Page >= 1 && view.Page <= pageCount;
            if (!double.IsNaN(view.Zoom) && view.Zoom != Zoom)
            {
                setZoom(this, view.Zoom);
            }

            if (pageChanges)
            {
                _offsets.Queue(view.HorizontalOffset, view.VerticalOffset, true, false);
                showPage(this, view.Page);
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

    private ViewState Capture()
    {
        return new ViewState(Page, Zoom, HorizontalOffset, VerticalOffset);
    }
}
