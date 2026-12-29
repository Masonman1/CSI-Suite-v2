using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class MarkupMove
{
    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private IMarkup? _item;
    private Point _last;

    public MarkupMove(MarkupLayer layer, DrawingGroup preview)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(preview);
        _layer = layer;
        _preview = preview;
    }

    public bool Active => _item is not null;

    internal IMarkup? Item => _item;

    public void Begin(IMarkup item, Point point)
    {
        ArgumentNullException.ThrowIfNull(item);
        _item = item;
        _last = point;
    }

    public void Move(Point point)
    {
        if (_item is null)
        {
            return;
        }

        _item.Translate(point - _last);
        _last = point;
        ShowPreview();
    }

    public void End()
    {
        if (_item is null)
        {
            return;
        }

        _item = null;
        SurfaceTool.ClearPreview(_preview);

        _layer.Rebuild();
    }

    private void ShowPreview()
    {
        if (_item is null)
        {
            return;
        }

        using var context = _preview.Open();
        _item.Draw(context);
    }
}
