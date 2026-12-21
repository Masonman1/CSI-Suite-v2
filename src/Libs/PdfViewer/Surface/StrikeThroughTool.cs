using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class StrikeThroughTool : BandTool
{
    public StrikeThroughTool(
        MarkupLayer layer,
        DrawingGroup preview,
        SurfaceToolDefaults defaults,
        IReadOnlyList<PageFragment> fragments)
        : base(layer, preview, defaults, fragments)
    {
    }

    protected override IMarkup Create(IReadOnlyList<Rect> bands)
    {
        return new StrikeThroughMarkup(bands, Defaults.Stroke);
    }
}
