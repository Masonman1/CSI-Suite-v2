using System.Windows;
using System.Windows.Input;

namespace PdfViewer;

internal sealed class SelectTool : IPointerTool
{
    private readonly Action<PagePane, Point> _beginBand;
    private readonly Action<PagePane, MouseWheelEventArgs> _wheelZoom;

    public SelectTool(Action<PagePane, Point> beginBand, Action<PagePane, MouseWheelEventArgs> wheelZoom)
    {
        ArgumentNullException.ThrowIfNull(beginBand);
        ArgumentNullException.ThrowIfNull(wheelZoom);
        _beginBand = beginBand;
        _wheelZoom = wheelZoom;
    }

    public Cursor? Cursor => null;

    public void OnActivated()
    {
    }

    public void OnDeactivated()
    {
    }

    public void OnPointerDown(PagePane pane, MouseButtonEventArgs e)
    {
        _beginBand(pane, e.GetPosition(pane.PageImage));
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
