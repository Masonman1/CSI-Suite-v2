using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class HighlightTool : ISurfaceTool
{
    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private readonly SurfaceToolDefaults _defaults;
    private readonly IReadOnlyList<PageFragment> _fragments;
    private Point? _origin;

    public event Action<IMarkup>? Committed;

    public HighlightTool(
        MarkupLayer layer,
        DrawingGroup preview,
        SurfaceToolDefaults defaults,
        IReadOnlyList<PageFragment> fragments)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentNullException.ThrowIfNull(fragments);
        _layer = layer;
        _preview = preview;
        _defaults = defaults;
        _fragments = fragments;
    }

    public bool Pending => _origin is not null;

    public void PointerDown(Point point)
    {
        _origin = point;
    }

    public void PointerMove(Point point)
    {
        if (_origin is not Point origin)
        {
            return;
        }

        Show(origin, point);
    }

    public void PointerUp(Point point)
    {
        if (_origin is not Point origin)
        {
            return;
        }

        _origin = null;
        var bands = Words(origin, point);
        using (_preview.Open())
        {
        }

        if (bands.Count == 0)
        {
            return;
        }

        var markup = new HighlightMarkup(bands, _defaults.Color);
        _layer.Add(markup);
        _layer.Rebuild();
        Committed?.Invoke(markup);
    }

    public void Cancel()
    {
        _origin = null;
        using (_preview.Open())
        {
        }
    }

    private void Show(Point origin, Point point)
    {
        using var context = _preview.Open();
        var bands = Words(origin, point);
        if (bands.Count == 0)
        {
            return;
        }

        new HighlightMarkup(bands, _defaults.Color).Draw(context);
    }

    private List<Rect> Words(Point origin, Point point)
    {
        var drag = Drag(origin, point);
        var bands = new List<Rect>();
        foreach (var fragment in _fragments)
        {
            var bounds = fragment.Bounds;
            if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
            {
                continue;
            }

            if (bounds.IntersectsWith(drag))
            {
                bands.Add(bounds);
            }
        }

        return bands;
    }

    private static Rect Drag(Point origin, Point point)
    {
        var left = Math.Min(origin.X, point.X);
        var top = Math.Min(origin.Y, point.Y);
        var right = Math.Max(origin.X, point.X);
        var bottom = Math.Max(origin.Y, point.Y);
        var pad = SurfaceHandle.MinimumSize;
        if (right - left < pad)
        {
            var mid = (left + right) / 2;
            left = mid - pad;
            right = mid + pad;
        }

        if (bottom - top < pad)
        {
            var mid = (top + bottom) / 2;
            top = mid - pad;
            bottom = mid + pad;
        }

        return new Rect(new Point(left, top), new Point(right, bottom));
    }
}
