using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class RectangleTool : SurfaceTool
{
    public RectangleTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults)
        : base(layer, preview, defaults)
    {
    }

    protected override IMarkup Create(Point origin, Point point)
    {
        return new RectangleMarkup(origin, point, Stroke);
    }

    protected override bool IsValid(Point origin, Point point)
    {
        var bounds = new Rect(origin, point);
        return bounds.Width >= SurfaceHandle.MinimumSize && bounds.Height >= SurfaceHandle.MinimumSize;
    }
}
