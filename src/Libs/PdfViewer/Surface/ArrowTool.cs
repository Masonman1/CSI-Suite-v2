using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class ArrowTool : SegmentTool
{
    public ArrowTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults)
        : base(layer, preview, defaults)
    {
    }

    protected override IMarkup Create(Point origin, Point point)
    {
        return new ArrowMarkup(origin, point, Stroke);
    }
}
