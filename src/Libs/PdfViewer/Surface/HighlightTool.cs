using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class HighlightTool : BandTool
{
    private readonly BandOffset _offset;

    public HighlightTool(
        MarkupLayer layer,
        DrawingGroup preview,
        SurfaceToolDefaults defaults,
        IReadOnlyList<PageFragment> fragments,
        BandOffset offset)
        : base(layer, preview, defaults, fragments)
    {
        ArgumentNullException.ThrowIfNull(offset);
        _offset = offset;
    }

    protected override IMarkup Create(IReadOnlyList<Rect> bands)
    {
        return new HighlightMarkup(bands, Defaults.Color, _offset);
    }

    protected override void DrawPreview(DrawingContext context, Rect drag)
    {
        new HighlightMarkup(new[] { drag }, Defaults.Color, _offset).Draw(context);
    }
}
