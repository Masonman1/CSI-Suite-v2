using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class CropTool : ISurfaceTool
{
    private readonly DrawingGroup _preview;
    private readonly Action<IReadOnlyList<Point>> _completed;
    private readonly List<Point> _vertices = [];
    private Point? _origin;
    private Point? _cursor;
    private Point _press;
    private bool _rectangle;

    public CropTool(DrawingGroup preview, Action<IReadOnlyList<Point>> completed)
    {
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(completed);
        _preview = preview;
        _completed = completed;
    }

    public event Action<IMarkup>? Committed;

    public Cursor Cursor => Cursors.Cross;

    public bool Pending => _origin is not null || _vertices.Count > 0;

    public bool CanFinish => !_rectangle && _vertices.Count >= PdfCropRewrite.MinimumVertices;

    public void PointerDown(Point point)
    {
        if (_rectangle)
        {
            return;
        }

        if (_vertices.Count == 0)
        {
            _origin = point;
            _press = point;
            _cursor = point;
            return;
        }

        _vertices.Add(point);
        _cursor = point;
        ShowPolyline();
    }

    public void PointerMove(Point point)
    {
        if (_origin is Point origin && _vertices.Count == 0)
        {
            _cursor = point;
            if (_rectangle || SurfaceTool.Dragged(_press, point))
            {
                _rectangle = true;
                ShowRectangle(origin, point);
            }

            return;
        }

        if (_vertices.Count == 0)
        {
            return;
        }

        _cursor = point;
        ShowPolyline();
    }

    public void PointerUp(Point point)
    {
        if (_origin is not Point origin || _vertices.Count > 0)
        {
            return;
        }

        if (_rectangle || SurfaceTool.Dragged(_press, point))
        {
            CommitRectangle(origin, point);
            return;
        }

        _origin = null;
        _vertices.Add(origin);
        _cursor = origin;
        ShowPolyline();
    }

    public bool DoubleClick(Point point)
    {
        return Finish();
    }

    public bool Finish()
    {
        if (!CanFinish)
        {
            return _vertices.Count > 0 || _rectangle;
        }

        Complete(_vertices.ToArray());
        return true;
    }

    public void Cancel()
    {
        if (!Pending)
        {
            SurfaceTool.ClearPreview(_preview);
            return;
        }

        Reset();
        SurfaceTool.ClearPreview(_preview);
    }

    private void CommitRectangle(Point origin, Point point)
    {
        if (!SurfaceHandle.HasMinimumSize(origin, point))
        {
            Cancel();
            return;
        }

        var box = new Rect(origin, point);
        Complete([box.TopLeft, box.TopRight, box.BottomRight, box.BottomLeft]);
    }

    private void Complete(IReadOnlyList<Point> vertices)
    {
        Reset();
        SurfaceTool.ClearPreview(_preview);
        _completed(vertices);
    }

    private void ShowRectangle(Point origin, Point cursor)
    {
        using var context = _preview.Open();
        context.DrawRectangle(null, Pen(), new Rect(origin, cursor));
    }

    private void ShowPolyline()
    {
        if (_cursor is not Point cursor || _vertices.Count == 0)
        {
            return;
        }

        using var context = _preview.Open();
        var pen = Pen();
        var previous = _vertices[0];
        SurfaceHandle.Draw(context, pen, previous);
        for (var index = 1; index < _vertices.Count; index++)
        {
            context.DrawLine(pen, previous, _vertices[index]);
            previous = _vertices[index];
        }

        context.DrawLine(pen, previous, cursor);
    }

    private void Reset()
    {
        _vertices.Clear();
        _origin = null;
        _cursor = null;
        _rectangle = false;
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
