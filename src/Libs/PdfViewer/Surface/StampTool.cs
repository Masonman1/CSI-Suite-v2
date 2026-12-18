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

        _layer.Add(_source.Place(point));
        _layer.Rebuild();
    }
}
