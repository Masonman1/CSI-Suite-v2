using System.Windows.Input;

namespace PdfViewer;

internal sealed class PanTool : PointerTool
{
    private readonly PagePane _primary;
    private readonly PagePane _secondary;
    private readonly PanDrag _drag = new();

    public PanTool(
        PagePane primary,
        PagePane secondary,
        ContinuousScrollTool scroll,
        Func<PagePane, bool> isActive,
        Action<PagePane, MouseWheelEventArgs> wheelZoom)
        : base(scroll, isActive, wheelZoom)
    {
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(secondary);
        _primary = primary;
        _secondary = secondary;
    }

    public override void OnDeactivated()
    {
        _drag.End(_primary);
        _drag.End(_secondary);
    }

    public override void OnPointerMove(PagePane pane, MouseEventArgs e)
    {
        if (!_drag.IsOn(pane))
        {
            return;
        }

        _drag.Move(e.GetPosition(pane.Viewport));
        e.Handled = true;
    }

    public override void OnPointerUp(PagePane pane, MouseButtonEventArgs e)
    {
        if (!_drag.IsOn(pane))
        {
            return;
        }

        _drag.End(pane);
        e.Handled = true;
    }

    public override void OnLostCapture(PagePane pane)
    {
        _drag.End(pane);
    }

    protected override Cursor? ChooseCursor(PagePane pane)
    {
        return ToolCursor.Pan;
    }

    protected override void Down(PagePane pane, MouseButtonEventArgs e)
    {
        _drag.Begin(pane, e.GetPosition(pane.Viewport));
        pane.Viewport.CaptureMouse();
        e.Handled = true;
    }
}
