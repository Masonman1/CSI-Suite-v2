using System.Windows;

namespace PdfViewer;

internal sealed class StampTool : ISurfaceTool
{
    private readonly MarkupLayer _layer;
    private readonly StampSource? _source;

    public StampTool(MarkupLayer layer, StampSource? source)
    {
        ArgumentNullException.ThrowIfNull(layer);
        _layer = layer;
        _source = source;
    }

    public event Action<IMarkup>? Committed;

    public void PointerDown(Point point)
    {
    }

    public void PointerMove(Point point)
    {
    }

    public void PointerUp(Point point)
    {
        if (_source is null)
        {
            return;
        }

        var markup = _source.Place(point);
        _layer.Add(markup);
        _layer.Rebuild();
        Committed?.Invoke(markup);
    }
}
