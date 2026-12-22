using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class StampTool : ISurfaceTool
{
    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private readonly StampSource? _source;

    public StampTool(MarkupLayer layer, DrawingGroup preview, StampSource? source)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(preview);
        _layer = layer;
        _preview = preview;
        _source = source;
    }

    public event Action<IMarkup>? Committed;

    public Cursor Cursor => Cursors.Cross;

    public void PointerDown(Point point)
    {
    }

    public void PointerMove(Point point)
    {
        if (_source is null)
        {
            return;
        }

        using var context = _preview.Open();
        _source.Place(point).Draw(context);
    }

    public void PointerUp(Point point)
    {
        if (_source is null)
        {
            return;
        }

        SurfaceTool.ClearPreview(_preview);
        var markup = _source.Place(point);
        _layer.Add(markup);
        _layer.Rebuild();
        Committed?.Invoke(markup);
    }

    public void Cancel()
    {
        SurfaceTool.ClearPreview(_preview);
    }
}
