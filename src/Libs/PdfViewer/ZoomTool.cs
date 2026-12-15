using System.Windows.Input;

namespace PdfViewer;

internal sealed class ZoomTool : IPointerTool
{
    private readonly double _wheelFactor;
    private readonly Action<PagePane, double, MouseEventArgs> _zoomAt;
    private readonly Func<bool> _zoomOut;
    private readonly Action<PagePane, MouseWheelEventArgs> _wheelZoom;

    public ZoomTool(
        double wheelFactor,
        Action<PagePane, double, MouseEventArgs> zoomAt,
        Func<bool> zoomOut,
        Action<PagePane, MouseWheelEventArgs> wheelZoom)
    {
        ArgumentNullException.ThrowIfNull(zoomAt);
        ArgumentNullException.ThrowIfNull(zoomOut);
        ArgumentNullException.ThrowIfNull(wheelZoom);
        _wheelFactor = wheelFactor;
        _zoomAt = zoomAt;
        _zoomOut = zoomOut;
        _wheelZoom = wheelZoom;
    }

    public Cursor? Cursor => PdfViewerControl.ZoomInCursor;

    public void OnActivated()
    {
    }

    public void OnDeactivated()
    {
    }

    public void OnPointerDown(PagePane pane, MouseButtonEventArgs e)
    {
        _zoomAt(pane, _zoomOut() ? 1d / _wheelFactor : _wheelFactor, e);
        e.Handled = true;
    }

    public void OnPointerMove(PagePane pane, MouseEventArgs e)
    {
    }

    public void OnPointerUp(PagePane pane, MouseButtonEventArgs e)
    {
    }

    public void OnWheel(PagePane pane, MouseWheelEventArgs e)
    {
        _wheelZoom(pane, e);
    }
}
