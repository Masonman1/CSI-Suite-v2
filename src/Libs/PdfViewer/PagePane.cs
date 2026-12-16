using System.Windows.Controls;
using System.Windows.Threading;

namespace PdfViewer;

internal readonly record struct ViewSnapshot(int Page, double Zoom, double HorizontalOffset, double VerticalOffset);

internal sealed class PagePane : IDisposable
{
    public const int ViewHistoryLimit = 32;

    private readonly List<ViewSnapshot> _back = [];
    private readonly List<ViewSnapshot> _forward = [];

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

    public int Page { get; set; }

    public double Zoom { get; set; } = 1;

    public int ShowDepth { get; set; }

    public int LayoutDepth { get; set; }

    public bool PaintPending { get; set; }

    public bool Continuous { get; set; }

    public bool SuppressHistory { get; set; }

    public bool Panning { get; set; }

    public System.Windows.Point PanOrigin { get; set; }

    public double PanStartHorizontal { get; set; }

    public double PanStartVertical { get; set; }

    public bool HasPendingOffset { get; set; }

    public bool ApplyHorizontal { get; set; }

    public bool PendingVerticalFromBottom { get; set; }

    public double PendingHorizontal { get; set; }

    public double PendingVertical { get; set; }

    public ViewSnapshot Capture()
    {
        return new ViewSnapshot(Page, Zoom, Viewport.HorizontalOffset, Viewport.VerticalOffset);
    }

    public void Remember(ViewSnapshot snapshot)
    {
        if (SuppressHistory)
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

    public bool TryBack(out ViewSnapshot snapshot)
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

    public bool TryForward(out ViewSnapshot snapshot)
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

    public void PushBack(ViewSnapshot snapshot)
    {
        _back.Add(snapshot);
        if (_back.Count > ViewHistoryLimit)
        {
            _back.RemoveAt(0);
        }
    }

    public void PushForward(ViewSnapshot snapshot)
    {
        _forward.Add(snapshot);
        if (_forward.Count > ViewHistoryLimit)
        {
            _forward.RemoveAt(0);
        }
    }

    public void ClearHistory()
    {
        _back.Clear();
        _forward.Clear();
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
