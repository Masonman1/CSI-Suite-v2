using System.Windows;
using System.Windows.Input;

namespace PdfViewer;

internal sealed class SelectTool : IPointerTool
{
    private readonly PagePane _secondary;
    private readonly ContinuousScrollTool _scroll;
    private readonly Func<PagePane, bool> _isActive;
    private readonly Action<PagePane, MouseWheelEventArgs> _wheelZoom;

    private bool _banding;
    private PagePane? _bandPane;
    private Point _bandOrigin;

    public SelectTool(
        PagePane secondary,
        ContinuousScrollTool scroll,
        Func<PagePane, bool> isActive,
        Action<PagePane, MouseWheelEventArgs> wheelZoom)
    {
        ArgumentNullException.ThrowIfNull(secondary);
        ArgumentNullException.ThrowIfNull(scroll);
        ArgumentNullException.ThrowIfNull(isActive);
        ArgumentNullException.ThrowIfNull(wheelZoom);
        _secondary = secondary;
        _scroll = scroll;
        _isActive = isActive;
        _wheelZoom = wheelZoom;
        PrimaryOverlay = new BandOverlay();
        SecondaryOverlay = new BandOverlay();
    }

    public BandOverlay PrimaryOverlay { get; }

    public BandOverlay SecondaryOverlay { get; }

    public Rect Band => PrimaryOverlay.Band;

    public Cursor? CursorFor(PagePane pane)
    {
        return _scroll.Resolve(pane, _isActive(pane), null);
    }

    public void OnActivated()
    {
    }

    public void OnDeactivated()
    {
        ClearBand();
    }

    public void OnPointerDown(PagePane pane, MouseButtonEventArgs e)
    {
        BeginBand(pane, e.GetPosition(pane.PageImage));
        e.Handled = true;
    }

    public void OnPointerMove(PagePane pane, MouseEventArgs e)
    {
        if (!_banding || !ReferenceEquals(pane, _bandPane))
        {
            return;
        }

        Overlay(pane).Show(new Rect(_bandOrigin, e.GetPosition(pane.PageImage)), pane.Zoom);
        e.Handled = true;
    }

    public void OnPointerUp(PagePane pane, MouseButtonEventArgs e)
    {
        if (EndBand(pane))
        {
            e.Handled = true;
        }
    }

    public void OnLostCapture(PagePane pane)
    {
        EndBand(pane);
    }

    public void OnWheel(PagePane pane, MouseWheelEventArgs e)
    {
        _scroll.OnWheel(pane, e, _wheelZoom);
    }

    public bool TryCopy(KeyEventArgs e)
    {
        return false;
    }

    public void SetZoom(PagePane pane, double zoom)
    {
        Overlay(pane).SetZoom(zoom);
    }

    private void BeginBand(PagePane pane, Point origin)
    {
        ClearBand();
        _bandPane = pane;
        _bandOrigin = origin;
        _banding = true;
        Overlay(pane).Show(new Rect(origin, origin), pane.Zoom);
        pane.Viewport.CaptureMouse();
    }

    private bool EndBand(PagePane pane)
    {
        if (!_banding || !ReferenceEquals(pane, _bandPane))
        {
            return false;
        }

        _banding = false;
        pane.ReleaseCapture();
        return true;
    }

    private void ClearBand()
    {
        var pane = _bandPane;
        _banding = false;
        _bandPane = null;
        PrimaryOverlay.Hide();
        SecondaryOverlay.Hide();
        pane?.ReleaseCapture();
    }

    private BandOverlay Overlay(PagePane pane)
    {
        return ReferenceEquals(pane, _secondary) ? SecondaryOverlay : PrimaryOverlay;
    }
}
