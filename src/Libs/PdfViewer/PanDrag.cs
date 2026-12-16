using System.Windows;

namespace PdfViewer;

internal sealed class PanDrag
{
    private PagePane? _pane;
    private Point _origin;
    private double _startHorizontal;
    private double _startVertical;

    public bool Moved { get; private set; }

    public bool IsOn(PagePane pane)
    {
        return ReferenceEquals(_pane, pane);
    }

    public void Begin(PagePane pane, Point origin)
    {
        ArgumentNullException.ThrowIfNull(pane);
        Moved = false;
        _pane = pane;
        _origin = origin;
        _startHorizontal = pane.HorizontalOffset;
        _startVertical = pane.VerticalOffset;
    }

    public void Move(Point position)
    {
        if (_pane is null)
        {
            return;
        }

        var delta = position - _origin;
        if (Math.Abs(delta.X) >= SystemParameters.MinimumHorizontalDragDistance
            || Math.Abs(delta.Y) >= SystemParameters.MinimumVerticalDragDistance)
        {
            Moved = true;
        }

        _pane.ScrollTo(_startHorizontal - delta.X, _startVertical - delta.Y);
    }

    public void End(PagePane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (!ReferenceEquals(_pane, pane))
        {
            return;
        }

        var startHorizontal = _startHorizontal;
        var startVertical = _startVertical;
        _pane = null;
        pane.ReleaseCapture();
        if (pane.HorizontalOffset != startHorizontal || pane.VerticalOffset != startVertical)
        {
            pane.History.Remember(new ViewState(pane.Page, pane.Zoom, startHorizontal, startVertical));
        }
    }
}
