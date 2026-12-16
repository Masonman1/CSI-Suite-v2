using System.Windows.Input;

namespace PdfViewer;

internal sealed class ZoomTool : PointerTool
{
    internal static Cursor ZoomInCursor { get; } = MagnifierCursor.ZoomIn;

    internal static Cursor ZoomOutCursor { get; } = MagnifierCursor.ZoomOut;

    private readonly double _wheelFactor;
    private readonly Action<PagePane, double, MouseEventArgs> _zoomAt;
    private readonly Func<bool> _zoomOut;

    public ZoomTool(
        double wheelFactor,
        Action<PagePane, double, MouseEventArgs> zoomAt,
        Func<bool> zoomOut,
        ContinuousScrollTool scroll,
        Func<PagePane, bool> isActive,
        Action<PagePane, MouseWheelEventArgs> wheelZoom,
        Func<PagePane, MouseEventArgs, bool> toolHandles)
        : base(scroll, isActive, wheelZoom, toolHandles)
    {
        ArgumentNullException.ThrowIfNull(zoomAt);
        ArgumentNullException.ThrowIfNull(zoomOut);
        _wheelFactor = wheelFactor;
        _zoomAt = zoomAt;
        _zoomOut = zoomOut;
    }

    protected override Cursor? ChooseCursor(PagePane pane)
    {
        return _zoomOut() ? ZoomOutCursor : ZoomInCursor;
    }

    protected override void Down(PagePane pane, MouseButtonEventArgs e)
    {
        _zoomAt(pane, _zoomOut() ? 1d / _wheelFactor : _wheelFactor, e);
        e.Handled = true;
    }
}
