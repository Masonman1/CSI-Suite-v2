using System.Windows;
using System.Windows.Input;

namespace PdfViewer;

internal sealed class SelectTool : PointerTool
{
    private readonly PanePair<BandOverlay> _overlays;
    private readonly DragCapture _drag = new();
    private readonly Action<PagePane, Point, Rect> _chosen;

    private Point _bandOrigin;

    public SelectTool(
        PagePane secondary,
        ContinuousScrollTool scroll,
        Func<PagePane, bool> isActive,
        Action<PagePane, MouseWheelEventArgs> wheelZoom,
        Action<PagePane, Point, Rect> chosen)
        : base(scroll, isActive, wheelZoom)
    {
        ArgumentNullException.ThrowIfNull(secondary);
        ArgumentNullException.ThrowIfNull(chosen);
        _overlays = new PanePair<BandOverlay>(secondary, new BandOverlay(), new BandOverlay());
        _chosen = chosen;
    }

    public BandOverlay PrimaryOverlay => _overlays.Primary;

    public BandOverlay SecondaryOverlay => _overlays.Secondary;

    public Rect Band => PrimaryOverlay.Band;

    public override void OnDeactivated()
    {
        ClearBand();
    }

    public override void OnPointerMove(PagePane pane, MouseEventArgs e)
    {
        if (!_drag.IsOn(pane))
        {
            return;
        }

        _overlays.For(pane).Show(new Rect(_bandOrigin, pane.Scale.ToPage(e.GetPosition(pane.PageImage))), pane.Zoom);
        e.Handled = true;
    }

    public override void OnPointerUp(PagePane pane, MouseButtonEventArgs e)
    {
        if (!_drag.End(pane))
        {
            return;
        }

        e.Handled = true;
        _chosen(pane, _bandOrigin, _overlays.For(pane).Band);
    }

    public override void OnLostCapture(PagePane pane)
    {
        _drag.End(pane);
    }

    public void SetZoom(PagePane pane, double zoom)
    {
        _overlays.For(pane).SetZoom(zoom);
    }

    protected override Cursor? ChooseCursor(PagePane pane)
    {
        return null;
    }

    protected override void Down(PagePane pane, MouseButtonEventArgs e)
    {
        BeginBand(pane, pane.Scale.ToPage(e.GetPosition(pane.PageImage)));
        e.Handled = true;
    }

    private void BeginBand(PagePane pane, Point origin)
    {
        ClearBand();
        _bandOrigin = origin;
        _overlays.For(pane).Show(new Rect(origin, origin), pane.Zoom);
        _drag.Begin(pane);
    }

    private void ClearBand()
    {
        _drag.Cancel();
        PrimaryOverlay.Hide();
        SecondaryOverlay.Hide();
    }
}
