using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class HighlightTool : ISurfaceTool
{
    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private readonly SurfaceToolDefaults _defaults;
    private readonly IReadOnlyList<PageFragment> _fragments;
    private readonly DrawingGroup _content;
    private Point? _origin;

    public event Action<IMarkup>? Committed;

    public HighlightTool(
        MarkupLayer layer,
        DrawingGroup preview,
        SurfaceToolDefaults defaults,
        IReadOnlyList<PageFragment> fragments,
        DrawingGroup content)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentNullException.ThrowIfNull(fragments);
        ArgumentNullException.ThrowIfNull(content);
        _layer = layer;
        _preview = preview;
        _defaults = defaults;
        _fragments = fragments;
        _content = content;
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
        SurfaceTool.ClearPreview(_preview);
        if (NearZero(origin, point))
        {
            return;
        }

        var bands = Words(origin, point);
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
        SurfaceTool.ClearPreview(_preview);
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

            var cover = HighlightBand.Cover(fragment, _content);
            if (cover.IsEmpty || cover.Width <= 0 || cover.Height <= 0)
            {
                continue;
            }

            if (cover.IntersectsWith(drag))
            {
                bands.Add(cover);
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
        return new Rect(new Point(left, top), new Point(right, bottom));
    }

    private static bool NearZero(Point origin, Point point)
    {
        var drag = Drag(origin, point);
        return drag.Width < SurfaceHandle.MinimumSize && drag.Height < SurfaceHandle.MinimumSize;
    }
}
