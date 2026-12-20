using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal abstract class SurfaceTool : ISurfaceTool
{
    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private readonly SurfaceToolDefaults _defaults;
    private readonly bool _dragOnly;
    private Point? _origin;
    private Point _press;
    private bool _pressed;
    private bool _awaitingEnd;

    protected SurfaceTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults, bool dragOnly = false)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(defaults);
        _layer = layer;
        _preview = preview;
        _defaults = defaults;
        _dragOnly = dragOnly;
    }

    protected SurfaceStroke Stroke => _defaults.Stroke;

    protected SurfaceText Text => _defaults.Text;

    internal event Action<IMarkup>? Committed;

    public bool Pending => _origin is not null;

    public void PointerDown(Point point)
    {
        if (_dragOnly)
        {
            _origin = point;
            _press = point;
            _pressed = true;
            _awaitingEnd = false;
            return;
        }

        if (_origin is null)
        {
            _origin = point;
            _press = point;
            _pressed = true;
            _awaitingEnd = false;
            return;
        }

        if (_awaitingEnd)
        {
            _press = point;
            _pressed = true;
        }
    }

    public void PointerMove(Point point)
    {
        if (_origin is not Point origin)
        {
            return;
        }

        if (!_pressed && !_awaitingEnd)
        {
            return;
        }

        ShowPreview(_preview, origin, point);
    }

    public void PointerUp(Point point)
    {
        if (_origin is not Point origin)
        {
            return;
        }

        if (_dragOnly || _awaitingEnd)
        {
            Commit(origin, point);
            return;
        }

        if (!_pressed)
        {
            return;
        }

        _pressed = false;
        if (Dragged(_press, point))
        {
            Commit(origin, point);
            return;
        }

        _awaitingEnd = true;
        ShowPreview(_preview, origin, point);
    }

    public void Cancel()
    {
        Reset();
        ClearPreview();
    }

    protected abstract void ShowPreview(DrawingGroup preview, Point origin, Point point);

    protected abstract IMarkup Create(Point origin, Point point);

    protected abstract bool IsValid(Point origin, Point point);

    private void Commit(Point origin, Point point)
    {
        Reset();
        ClearPreview();
        if (!IsValid(origin, point))
        {
            return;
        }

        var markup = Create(origin, point);
        _layer.Add(markup);
        _layer.Rebuild();
        Committed?.Invoke(markup);
    }

    private void Reset()
    {
        _origin = null;
        _pressed = false;
        _awaitingEnd = false;
    }

    private void ClearPreview()
    {
        using (_preview.Open())
        {
        }
    }

    private static bool Dragged(Point press, Point point)
    {
        var threshold = Math.Max(
            SystemParameters.MinimumHorizontalDragDistance,
            SystemParameters.MinimumVerticalDragDistance);
        return (point - press).Length >= threshold;
    }
}
