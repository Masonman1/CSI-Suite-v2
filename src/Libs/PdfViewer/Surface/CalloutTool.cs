using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class CalloutTool : ISurfaceTool
{
    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private readonly SurfaceToolDefaults _defaults;
    private Point _press;
    private Point _tip;
    private bool _pressed;
    private bool _armed;

    public CalloutTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(defaults);
        _layer = layer;
        _preview = preview;
        _defaults = defaults;
    }

    public event Action<IMarkup>? Committed;

    public Cursor Cursor => Cursors.Cross;

    public bool Pending => _pressed || _armed;

    public void PointerDown(Point point)
    {
        if (_armed)
        {
            Commit(point);
            return;
        }

        _pressed = true;
        _press = point;
    }

    public void PointerMove(Point point)
    {
        if (!_armed)
        {
            return;
        }

        Show(_tip, point);
    }

    public void PointerUp(Point point)
    {
        if (!_pressed)
        {
            return;
        }

        _pressed = false;
        _tip = _press;
        _armed = true;
        Show(_tip, point);
    }

    public void Cancel()
    {
        _pressed = false;
        _armed = false;
        SurfaceTool.ClearPreview(_preview);
    }

    private void Commit(Point boxOrigin)
    {
        var markup = Surface.CalloutMarkup.Create(boxOrigin, _tip, _defaults.Text, _defaults.Callout);
        _pressed = false;
        _armed = false;
        SurfaceTool.ClearPreview(_preview);
        _layer.Add(markup);
        _layer.Rebuild();
        Committed?.Invoke(markup);
    }

    private void Show(Point tip, Point boxOrigin)
    {
        using var context = _preview.Open();
        Surface.CalloutMarkup.Create(boxOrigin, tip, _defaults.Text, _defaults.Callout).Draw(context);
    }
}
