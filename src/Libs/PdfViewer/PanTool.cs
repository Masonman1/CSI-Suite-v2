using System.Windows.Input;

namespace PdfViewer;

internal sealed class PanTool : PointerTool
{
    private readonly PagePane _primary;
    private readonly PagePane _secondary;
    private readonly Action<PagePane> _endPan;

    public PanTool(
        PagePane primary,
        PagePane secondary,
        Action<PagePane> endPan,
        ContinuousScrollTool scroll,
        Func<PagePane, bool> isActive,
        Action<PagePane, MouseWheelEventArgs> wheelZoom,
        Func<PagePane, MouseEventArgs, bool> toolHandles)
        : base(scroll, isActive, wheelZoom, toolHandles)
    {
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(secondary);
        ArgumentNullException.ThrowIfNull(endPan);
        _primary = primary;
        _secondary = secondary;
        _endPan = endPan;
    }

    public override void OnDeactivated()
    {
        _endPan(_primary);
        _endPan(_secondary);
    }

    public override void OnPointerMove(PagePane pane, MouseEventArgs e)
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

    public override void OnPointerUp(PagePane pane, MouseButtonEventArgs e)
    {
        if (!pane.Panning)
        {
            return;
        }

        _endPan(pane);
        e.Handled = true;
    }

    public override void OnLostCapture(PagePane pane)
    {
        _endPan(pane);
    }

    protected override Cursor? ChooseCursor(PagePane pane)
    {
        return Cursors.Hand;
    }

    protected override void Down(PagePane pane, MouseButtonEventArgs e)
    {
        pane.Panning = true;
        pane.PanOrigin = e.GetPosition(pane.Viewport);
        pane.PanStartHorizontal = pane.Viewport.HorizontalOffset;
        pane.PanStartVertical = pane.Viewport.VerticalOffset;
        pane.Viewport.CaptureMouse();
        e.Handled = true;
    }
}
