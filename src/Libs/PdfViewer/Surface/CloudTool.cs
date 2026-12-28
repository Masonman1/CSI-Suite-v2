using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class CloudTool : ISurfaceTool
{
    internal const double CloseTolerance = 8;

    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private readonly SurfaceToolDefaults _defaults;
    private readonly List<Point> _vertices = [];
    private Point? _cursor;
    private Point? _origin;

    public CloudTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults)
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

    public bool Pending => _origin is not null || _vertices.Count > 0;

    public bool CanFinish => _origin is null && _vertices.Count > 0;

    public void PointerDown(Point point)
    {
        if (_origin is not null)
        {
            return;
        }

        if (_vertices.Count == 0 && _defaults.Rectangle)
        {
            _origin = point;
            _cursor = point;
            ShowRectangle();
            return;
        }

        if (_vertices.Count >= CloudMarkup.MinimumVertices && NearStart(point))
        {
            TryCommit();
            return;
        }

        _vertices.Add(point);
        _cursor = point;
        Show();
    }

    public void PointerMove(Point point)
    {
        if (_origin is not null)
        {
            _cursor = point;
            ShowRectangle();
            return;
        }

        if (_vertices.Count == 0)
        {
            return;
        }

        _cursor = point;
        Show();
    }

    public void PointerUp(Point point)
    {
        if (_origin is not Point origin)
        {
            return;
        }

        CommitRectangle(origin, point);
    }

    public bool DoubleClick(Point point)
    {
        return CommitPending();
    }

    public bool Finish()
    {
        return CommitPending();
    }

    public void Cancel()
    {
        Reset();
        SurfaceTool.ClearPreview(_preview);
    }

    private bool CommitPending()
    {
        if (_origin is not null)
        {
            Cancel();
            return true;
        }

        if (_vertices.Count == 0)
        {
            return false;
        }

        if (_vertices.Count < CloudMarkup.MinimumVertices)
        {
            return true;
        }

        TryCommit();
        return true;
    }

    private void TryCommit()
    {
        Place(_vertices.ToArray());
    }

    private void CommitRectangle(Point origin, Point point)
    {
        if (!SurfaceHandle.HasMinimumSize(origin, point))
        {
            Reset();
            SurfaceTool.ClearPreview(_preview);
            return;
        }

        Place(Corners(origin, point));
    }

    private void Place(IReadOnlyList<Point> vertices)
    {
        Reset();
        SurfaceTool.ClearPreview(_preview);
        if (!CloudMarkup.IsValid(vertices))
        {
            return;
        }

        var markup = new CloudMarkup(vertices, _defaults.Stroke);
        _layer.Add(markup);
        _layer.Rebuild();
        Committed?.Invoke(markup);
    }

    private void Show()
    {
        if (_cursor is not Point cursor || _vertices.Count == 0)
        {
            return;
        }

        using var context = _preview.Open();
        var points = PreviewPoints(cursor);
        var pen = _defaults.Stroke.CreatePen();
        if (points.Count >= 2)
        {
            new CloudMarkup(points, _defaults.Stroke, closed: false).Draw(context);
        }

        SurfaceHandle.Draw(context, pen, _vertices[0]);
    }

    private void ShowRectangle()
    {
        if (_origin is not Point origin || _cursor is not Point cursor)
        {
            return;
        }

        using var context = _preview.Open();
        context.DrawRectangle(null, _defaults.Stroke.CreatePen(), new Rect(origin, cursor));
    }

    private List<Point> PreviewPoints(Point cursor)
    {
        var points = new List<Point>(_vertices.Count + 1);
        points.AddRange(_vertices);
        if (points.Count == 0 || points[^1] != cursor)
        {
            points.Add(cursor);
        }

        return points;
    }

    private bool NearStart(Point point)
    {
        return (_vertices[0] - point).Length <= CloseTolerance;
    }

    private void Reset()
    {
        _vertices.Clear();
        _cursor = null;
        _origin = null;
    }

    private static Point[] Corners(Point origin, Point point)
    {
        var box = new Rect(origin, point);
        return [box.TopLeft, box.TopRight, box.BottomRight, box.BottomLeft];
    }
}
