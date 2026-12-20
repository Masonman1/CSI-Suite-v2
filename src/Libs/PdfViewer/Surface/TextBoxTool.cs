using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TextBoxTool : SurfaceTool
{
    public TextBoxTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults)
        : base(layer, preview, defaults, dragOnly: true)
    {
    }

    protected override IMarkup Create(Point origin, Point point)
    {
        return new TextBoxMarkup(origin, point, Text);
    }

    protected override bool IsValid(Point origin, Point point)
    {
        return SurfaceHandle.HasMinimumSize(origin, point);
    }
}
