using System.Windows.Input;

namespace PdfViewer;

internal sealed class PanTool : IPointerTool
{
    private readonly PagePane _primary;
    private readonly PagePane _secondary;
    private readonly Action<PagePane> _endPan;
    private readonly ContinuousScrollTool _scroll;
    private readonly Func<PagePane, bool> _isActive;
    private readonly Action<PagePane, MouseWheelEventArgs> _wheelZoom;

    public PanTool(
        PagePane primary,
        PagePane secondary,
        Action<PagePane> endPan,
        ContinuousScrollTool scroll,
        Func<PagePane, bool> isActive,
        Action<PagePane, MouseWheelEventArgs> wheelZoom)
    {
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(secondary);
        ArgumentNullException.ThrowIfNull(endPan);
        ArgumentNullException.ThrowIfNull(scroll);
        ArgumentNullException.ThrowIfNull(isActive);
        ArgumentNullException.ThrowIfNull(wheelZoom);
        _primary = primary;
        _secondary = secondary;
        _endPan = endPan;
        _scroll = scroll;
        _isActive = isActive;
        _wheelZoom = wheelZoom;
    }

    public Cursor? CursorFor(PagePane pane)
    {
        return _scroll.Resolve(pane, _isActive(pane), Cursors.Hand);
    }

    public void OnActivated()
    {
    }

    public void OnDeactivated()
    {
        _endPan(_primary);
        _endPan(_secondary);
    }

    public void OnPointerDown(PagePane pane, MouseButtonEventArgs e)
    {
        pane.Panning = true;
        pane.PanOrigin = e.GetPosition(pane.Viewport);
        pane.PanStartHorizontal = pane.Viewport.HorizontalOffset;
        pane.PanStartVertical = pane.Viewport.VerticalOffset;
        pane.Viewport.CaptureMouse();
        e.Handled = true;
    }

    public void OnPointerMove(PagePane pane, MouseEventArgs e)
    {
        if (!pane.Panning)
        {
            return;
        }

        var delta = e.GetPosition(pane.Viewport) - pane.PanOrigin;
        pane.Viewport.ScrollToHorizontalOffset(pane.PanStartHorizontal - delta.X);
        pane.Viewport.ScrollToVerticalOffset(pane.PanStartVertical - delta.Y);
        e.Handled = true;
    }

    public void OnPointerUp(PagePane pane, MouseButtonEventArgs e)
    {
        if (!pane.Panning)
        {
            return;
        }

        _endPan(pane);
        e.Handled = true;
    }

    public void OnLostCapture(PagePane pane)
    {
        _endPan(pane);
    }

    public void OnWheel(PagePane pane, MouseWheelEventArgs e)
    {
        _scroll.OnWheel(pane, e, _wheelZoom);
    }

    public bool TryCopy(KeyEventArgs e)
    {
        return false;
    }
}
