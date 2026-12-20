using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class ArrowTool : SurfaceTool
{
    public ArrowTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults)
        : base(layer, preview, defaults)
    {
    }

    protected override IMarkup Create(Point origin, Point point)
    {
        return new ArrowMarkup(origin, point, Stroke);
    }

    protected override bool IsValid(Point origin, Point point)
    {
        return (point - origin).Length >= SurfaceHandle.MinimumSize;
    }
}
