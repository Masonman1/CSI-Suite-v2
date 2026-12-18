using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal abstract class SurfaceTool : ISurfaceTool
{
    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private readonly SurfaceToolDefaults _defaults;
    private Point? _origin;

    protected SurfaceTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(defaults);
        _layer = layer;
        _preview = preview;
        _defaults = defaults;
    }

    protected SurfaceStroke Stroke => _defaults.Stroke;

    protected SurfaceText Text => _defaults.Text;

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

        ShowPreview(_preview, origin, point);
    }

    public void PointerUp(Point point)
    {
        if (_origin is not Point origin)
        {
            return;
        }

        _origin = null;
        using (_preview.Open())
        {
        }

        _layer.Add(Create(origin, point));
        _layer.Rebuild();
    }

    protected abstract void ShowPreview(DrawingGroup preview, Point origin, Point point);

    protected abstract IMarkup Create(Point origin, Point point);
}
