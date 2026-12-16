using System.Windows.Input;

namespace PdfViewer;

internal abstract class PointerTool : IPointerTool
{
    private readonly ContinuousScrollTool _scroll;
    private readonly Func<PagePane, bool> _isActive;
    private readonly Action<PagePane, MouseWheelEventArgs> _wheelZoom;
    private readonly Func<PagePane, MouseEventArgs, bool> _toolHandles;

    protected PointerTool(
        ContinuousScrollTool scroll,
        Func<PagePane, bool> isActive,
        Action<PagePane, MouseWheelEventArgs> wheelZoom,
        Func<PagePane, MouseEventArgs, bool> toolHandles)
    {
        ArgumentNullException.ThrowIfNull(scroll);
        ArgumentNullException.ThrowIfNull(isActive);
        ArgumentNullException.ThrowIfNull(wheelZoom);
        ArgumentNullException.ThrowIfNull(toolHandles);
        _scroll = scroll;
        _isActive = isActive;
        _wheelZoom = wheelZoom;
        _toolHandles = toolHandles;
    }

    public Cursor? CursorFor(PagePane pane)
    {
        return ToolCursor.Resolve(pane, _isActive(pane), ChooseCursor(pane));
    }

    public virtual void OnDeactivated()
    {
    }

    public void OnPointerDown(PagePane pane, MouseButtonEventArgs e)
    {
        if (!_toolHandles(pane, e))
        {
            return;
        }

        Down(pane, e);
    }

    public virtual void OnPointerMove(PagePane pane, MouseEventArgs e)
    {
    }

    public virtual void OnPointerUp(PagePane pane, MouseButtonEventArgs e)
    {
    }

    public virtual void OnLostCapture(PagePane pane)
    {
    }

    public void OnWheel(PagePane pane, MouseWheelEventArgs e)
    {
        _scroll.OnWheel(pane, e, _wheelZoom);
    }

    public virtual bool TryCopy(KeyEventArgs e)
    {
        return false;
    }

    protected abstract Cursor? ChooseCursor(PagePane pane);

    protected abstract void Down(PagePane pane, MouseButtonEventArgs e);
}
