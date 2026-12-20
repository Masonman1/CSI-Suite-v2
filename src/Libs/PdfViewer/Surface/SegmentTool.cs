using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal abstract class SegmentTool : SurfaceTool
{
    protected SegmentTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults)
        : base(layer, preview, defaults)
    {
    }

    protected override bool IsValid(Point origin, Point point)
    {
        return (point - origin).Length >= SurfaceHandle.MinimumSize;
    }
}
