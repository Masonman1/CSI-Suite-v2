namespace PdfViewer;

internal sealed class DragCapture
{
    private bool _active;

    public PagePane? Pane { get; private set; }

    public bool IsOn(PagePane pane)
    {
        return _active && ReferenceEquals(pane, Pane);
    }

    public void Begin(PagePane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        Cancel();
        Pane = pane;
        _active = true;
        pane.Viewport.CaptureMouse();
    }

    public bool End(PagePane pane)
    {
        if (!IsOn(pane))
        {
            return false;
        }

        _active = false;
        pane.ReleaseCapture();
        return true;
    }

    public void Cancel()
    {
        var pane = Pane;
        var release = _active;
        _active = false;
        Pane = null;
        if (release)
        {
            pane?.ReleaseCapture();
        }
    }
}
