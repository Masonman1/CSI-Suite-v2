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
    private RectangleMarkup? _box;

    public CropTool(DrawingGroup preview, Action<Rect> completed)
    {
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(completed);
        _preview = preview;
        _completed = completed;
    }

    public event Action<IMarkup>? Committed;

    public Cursor Cursor => Cursors.Cross;

    public bool Pending => _origin is not null || _box is not null;

    public bool CanFinish => _box is not null;

    public IMarkup? Adjustable => _box;

    public void PointerDown(Point point)
    {
        if (_box is not null)
        {
            return;
        }

        _origin = point;
        _press = point;
    }

    public void PointerMove(Point point)
    {
        if (_box is not null)
        {
            Adjusted();
            return;
        }

        if (_origin is Point origin && SurfaceTool.Dragged(_press, point))
        {
            Show(new Rect(origin, point), handles: false);
        }
    }

    public void PointerUp(Point point)
    {
        if (_box is not null || _origin is not Point origin)
        {
            return;
        }

        if (!SurfaceTool.Dragged(_press, point) || !SurfaceHandle.HasMinimumSize(origin, point))
        {
            Cancel();
            return;
        }

        _origin = null;
        _box = new RectangleMarkup(origin, point, Stroke());
        Adjusted();
    }

    public void Adjusted()
    {
        if (_box is RectangleMarkup box)
        {
            Show(box.Bounds, handles: true);
        }
    }

    public bool Finish()
    {
        if (_box is not RectangleMarkup box)
        {
            return false;
        }

        Complete(box.Bounds);
        return true;
    }

    public void Cancel()
    {
        _box = null;
        SurfaceTool.ClearDrag(ref _origin, _preview);
    }

    private void Complete(Rect crop)
    {
        Cancel();
        _completed(crop);
    }

    private void Show(Rect box, bool handles)
    {
        using var context = _preview.Open();
        var pen = Pen();
        context.DrawRectangle(null, pen, box);
        if (handles)
        {
            SurfaceHandle.DrawCorners(context, pen, box);
        }
    }

    private static SurfaceStroke Stroke()
    {
        return new SurfaceStroke(
            OverlayResources.Get<SolidColorBrush>(OverlayResources.CropBrushKey).Color,
            OverlayResources.Get<double>(OverlayResources.PenWidthKey));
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
