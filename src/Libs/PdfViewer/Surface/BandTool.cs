using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal abstract class BandTool : ISurfaceTool
{
    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private readonly IReadOnlyList<PageFragment> _fragments;
    private readonly BandOffset _offset;
    private Point? _origin;

    protected BandTool(
        MarkupLayer layer,
        DrawingGroup preview,
        SurfaceToolDefaults defaults,
        IReadOnlyList<PageFragment> fragments,
        BandOffset offset)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentNullException.ThrowIfNull(fragments);
        ArgumentNullException.ThrowIfNull(offset);
        _layer = layer;
        _preview = preview;
        Defaults = defaults;
        _fragments = fragments;
        _offset = offset;
    }

    public event Action<IMarkup>? Committed;

    protected SurfaceToolDefaults Defaults { get; }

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

        var bands = _offset.Apply(HighlightBand.Lines(_fragments, Drag(origin, point)));
        if (bands.Count == 0)
        {
            return;
        }

        var markup = Create(bands);
        _layer.Add(markup);
        _layer.Rebuild();
        Committed?.Invoke(markup);
    }

    public void Cancel()
    {
        _origin = null;
        SurfaceTool.ClearPreview(_preview);
    }

    protected abstract IMarkup Create(IReadOnlyList<Rect> bands);

    protected abstract void DrawPreview(DrawingContext context, Rect drag);

    private void Show(Point origin, Point point)
    {
        using var context = _preview.Open();
        var drag = Drag(origin, point);
        if (drag.Width <= 0 || drag.Height <= 0)
        {
            return;
        }

        DrawPreview(context, drag);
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
