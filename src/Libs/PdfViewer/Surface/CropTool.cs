using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class CropTool : ISurfaceTool
{
    private readonly DrawingGroup _preview;
    private readonly Action<Rect> _completed;
    private Point? _origin;
    private Point _press;

    public CropTool(DrawingGroup preview, Action<Rect> completed)
    {
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(completed);
        _preview = preview;
        _completed = completed;
    }

    public event Action<IMarkup>? Committed;

    public Cursor Cursor => Cursors.Cross;

    public bool Pending => _origin is not null;

    public void PointerDown(Point point)
    {
        _origin = point;
        _press = point;
    }

    public void PointerMove(Point point)
    {
        if (_origin is Point origin && SurfaceTool.Dragged(_press, point))
        {
            ShowRectangle(origin, point);
        }
    }

    public void PointerUp(Point point)
    {
        if (_origin is not Point origin)
        {
            return;
        }

        if (!SurfaceTool.Dragged(_press, point) || !SurfaceHandle.HasMinimumSize(origin, point))
        {
            Cancel();
            return;
        }

        Complete(new Rect(origin, point));
    }

    public void Cancel()
    {
        SurfaceTool.ClearDrag(ref _origin, _preview);
    }

    private void Complete(Rect crop)
    {
        Cancel();
        _completed(crop);
    }

    private void ShowRectangle(Point origin, Point cursor)
    {
        using var context = _preview.Open();
        context.DrawRectangle(null, Pen(), new Rect(origin, cursor));
    }

    private static Pen Pen()
    {
        var pen = new Pen(
            OverlayResources.Get<SolidColorBrush>(OverlayResources.CropBrushKey),
            OverlayResources.Get<double>(OverlayResources.PenWidthKey));
        pen.Freeze();
        return pen;
    }
}
