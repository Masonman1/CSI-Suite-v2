using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class StrikeThroughTool : BandTool
{
    public StrikeThroughTool(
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
        return new StrikeThroughMarkup(bands, Defaults.Stroke);
    }

    protected override void DrawPreview(DrawingContext context, Rect drag)
    {
        new StrikeThroughMarkup(new[] { drag }, Defaults.Stroke).Draw(context);
    }
}
