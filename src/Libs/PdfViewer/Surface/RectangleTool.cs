using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class RectangleTool : SurfaceTool
{
    public RectangleTool(MarkupLayer layer, DrawingGroup preview)
        : base(layer, preview)
    {
    }

    protected override void ShowPreview(DrawingGroup preview, Point origin, Point point)
    {
        using var context = preview.Open();
        new RectangleMarkup(origin, point).Draw(context);
    }

    protected override IMarkup Create(Point origin, Point point)
    {
        return new RectangleMarkup(origin, point);
    }
}
