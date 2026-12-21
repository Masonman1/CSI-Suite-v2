using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class HighlightTool : BandTool
{
    public HighlightTool(
        MarkupLayer layer,
        DrawingGroup preview,
        SurfaceToolDefaults defaults,
        IReadOnlyList<PageFragment> fragments,
        BandOffset offset)
        : base(layer, preview, defaults, fragments, offset)
    {
    }

    protected override IMarkup Create(IReadOnlyList<Rect> bands)
    {
        return new HighlightMarkup(bands, Defaults.Color);
    }

    protected override void DrawPreview(DrawingContext context, Rect drag)
    {
        new HighlightMarkup(new[] { drag }, Defaults.Color).Draw(context);
    }
}
