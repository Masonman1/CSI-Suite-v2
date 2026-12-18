using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class LineTool : SurfaceTool
{
    public LineTool(MarkupLayer layer, DrawingGroup preview)
        : base(layer, preview)
    {
    }

    protected override void ShowPreview(DrawingGroup preview, Point origin, Point point)
    {
        using var context = preview.Open();
        new LineMarkup(origin, point).Draw(context);
    }

    protected override IMarkup Create(Point origin, Point point)
    {
        return new LineMarkup(origin, point);
    }
}
