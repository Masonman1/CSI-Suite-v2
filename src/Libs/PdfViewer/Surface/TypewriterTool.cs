using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TypewriterTool : SurfaceTool
{
    public TypewriterTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults)
        : base(layer, preview, defaults, dragOnly: true)
    {
    }

    protected override void ShowPreview(DrawingGroup preview, Point origin, Point point)
    {
        using var context = preview.Open();
        Create(origin, origin).Draw(context);
    }

    protected override IMarkup Create(Point origin, Point point)
    {
        return new TypewriterMarkup(origin, Text);
    }

    protected override bool IsValid(Point origin, Point point)
    {
        return true;
    }
}
