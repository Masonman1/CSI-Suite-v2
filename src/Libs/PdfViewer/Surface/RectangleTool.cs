using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class RectangleTool
{
    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private Point? _origin;

    public RectangleTool(MarkupLayer layer, DrawingGroup preview)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(preview);
        _layer = layer;
        _preview = preview;
    }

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

        ShowPreview(origin, point);
    }

    public void PointerUp(Point point)
    {
        if (_origin is not Point origin)
        {
            return;
        }

        _origin = null;
        ClearPreview();
        _layer.Add(new RectangleMarkup(origin, point));
        _layer.Rebuild();
    }

    private void ShowPreview(Point origin, Point point)
    {
        using var context = _preview.Open();
        context.DrawRectangle(null, RectangleMarkup.Stroke, new Rect(origin, point));
    }

    private void ClearPreview()
    {
        using (_preview.Open())
        {
        }
    }
}
