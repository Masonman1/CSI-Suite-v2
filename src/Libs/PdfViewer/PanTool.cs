using System.Windows.Input;

namespace PdfViewer;

internal sealed class PanTool : IPointerTool
{
    private readonly Action<PagePane> _endPan;
    private readonly Action<PagePane, MouseWheelEventArgs> _wheelZoom;

    public PanTool(Action<PagePane> endPan, Action<PagePane, MouseWheelEventArgs> wheelZoom)
    {
        ArgumentNullException.ThrowIfNull(endPan);
        ArgumentNullException.ThrowIfNull(wheelZoom);
        _endPan = endPan;
        _wheelZoom = wheelZoom;
    }

    public Cursor? Cursor => Cursors.Hand;

    public void OnActivated()
    {
    }

    public void OnDeactivated()
    {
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

    public void OnWheel(PagePane pane, MouseWheelEventArgs e)
    {
        _wheelZoom(pane, e);
    }
}
