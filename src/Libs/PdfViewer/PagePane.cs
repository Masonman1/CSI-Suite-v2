using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace PdfViewer;

internal sealed class PagePane : IDisposable
{
    public const int ViewHistoryLimit = 32;

    private readonly record struct ViewSnapshot(int Page, double Zoom, double HorizontalOffset, double VerticalOffset);

    private readonly List<ViewSnapshot> _back = [];
    private readonly List<ViewSnapshot> _forward = [];
    private bool _suppressHistory;
    private Point _panOrigin;
    private double _panStartHorizontal;
    private double _panStartVertical;
    private bool _applyHorizontal;
    private bool _pendingVerticalFromBottom;
    private double _pendingHorizontal;
    private double _pendingVertical;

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

    public bool HasPendingOffset { get; private set; }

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
        HasPendingOffset = true;
        _applyHorizontal = applyHorizontal;
        _pendingVerticalFromBottom = fromBottom;
        if (applyHorizontal)
        {
            _pendingHorizontal = horizontal;
        }

        _pendingVertical = vertical;
    }

    public void ClearPendingOffset()
    {
        HasPendingOffset = false;
    }

    public void ApplyPendingOffset()
    {
        if (!HasPendingOffset || Viewport.ViewportHeight <= 0)
        {
            return;
        }

        Viewport.UpdateLayout();
        if (_applyHorizontal)
        {
            Viewport.ScrollToHorizontalOffset(_pendingHorizontal);
        }

        var vertical = _pendingVerticalFromBottom
            ? Math.Max(0, Viewport.ScrollableHeight - _pendingVertical)
            : _pendingVertical;
        HasPendingOffset = false;
        Viewport.ScrollToVerticalOffset(vertical);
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
            Remember(new ViewSnapshot(Page, Zoom, startHorizontal, startVertical));
        }
    }

    public void RememberCurrent()
    {
        Remember(Capture());
    }

    public void ClearHistory()
    {
        _back.Clear();
        _forward.Clear();
    }

    public void WithoutHistory(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _suppressHistory = true;
        try
        {
            action();
        }
        finally
        {
            _suppressHistory = false;
        }
    }

    public void Travel(bool back, int pageCount, Action<PagePane, int> showPage, Action<PagePane, double> setZoom)
    {
        ArgumentNullException.ThrowIfNull(showPage);
        ArgumentNullException.ThrowIfNull(setZoom);
        if (Page < 1)
        {
            return;
        }

        if (back)
        {
            if (!TryBack(out var snapshot))
            {
                return;
            }

            var current = Capture();
            Restore(snapshot, pageCount, showPage, setZoom);
            PushForward(current);
            return;
        }

        if (!TryForward(out var forward))
        {
            return;
        }

        var present = Capture();
        Restore(forward, pageCount, showPage, setZoom);
        PushBack(present);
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

    private ViewSnapshot Capture()
    {
        return new ViewSnapshot(Page, Zoom, HorizontalOffset, VerticalOffset);
    }

    private void Remember(ViewSnapshot snapshot)
    {
        if (_suppressHistory)
        {
            return;
        }

        _back.Add(snapshot);
        if (_back.Count > ViewHistoryLimit)
        {
            _back.RemoveAt(0);
        }

        _forward.Clear();
    }

    private bool TryBack(out ViewSnapshot snapshot)
    {
        if (_back.Count == 0)
        {
            snapshot = default;
            return false;
        }

        snapshot = _back[^1];
        _back.RemoveAt(_back.Count - 1);
        return true;
    }

    private bool TryForward(out ViewSnapshot snapshot)
    {
        if (_forward.Count == 0)
        {
            snapshot = default;
            return false;
        }

        snapshot = _forward[^1];
        _forward.RemoveAt(_forward.Count - 1);
        return true;
    }

    private void PushBack(ViewSnapshot snapshot)
    {
        _back.Add(snapshot);
        if (_back.Count > ViewHistoryLimit)
        {
            _back.RemoveAt(0);
        }
    }

    private void PushForward(ViewSnapshot snapshot)
    {
        _forward.Add(snapshot);
        if (_forward.Count > ViewHistoryLimit)
        {
            _forward.RemoveAt(0);
        }
    }

    private void Restore(ViewSnapshot snapshot, int pageCount, Action<PagePane, int> showPage, Action<PagePane, double> setZoom)
    {
        WithoutHistory(() =>
        {
            var pageChanges = snapshot.Page != Page && snapshot.Page >= 1 && snapshot.Page <= pageCount;
            if (pageChanges)
            {
                QueueOffset(snapshot.HorizontalOffset, snapshot.VerticalOffset, true, false);
                showPage(this, snapshot.Page);
            }

            if (snapshot.Zoom != Zoom)
            {
                setZoom(this, snapshot.Zoom);
            }
        });
    }
}
