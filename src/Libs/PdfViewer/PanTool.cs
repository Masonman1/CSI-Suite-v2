using System.Windows.Input;

namespace PdfViewer;

internal sealed class PanTool : PointerTool
{
    private readonly PagePane _primary;
    private readonly PagePane _secondary;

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
        _primary.EndPan();
        _secondary.EndPan();
    }

    public override void OnPointerMove(PagePane pane, MouseEventArgs e)
    {
        if (!pane.Panning)
        {
            return;
        }

        pane.MovePan(e.GetPosition(pane.Viewport));
        e.Handled = true;
    }

    public override void OnPointerUp(PagePane pane, MouseButtonEventArgs e)
    {
        if (!pane.Panning)
        {
            return;
        }

        pane.EndPan();
        e.Handled = true;
    }

    public override void OnLostCapture(PagePane pane)
    {
        pane.EndPan();
    }

    protected override Cursor? ChooseCursor(PagePane pane)
    {
        return ToolCursor.Pan;
    }

    protected override void Down(PagePane pane, MouseButtonEventArgs e)
    {
        pane.BeginPan(e.GetPosition(pane.Viewport));
        pane.Viewport.CaptureMouse();
        e.Handled = true;
    }
}
