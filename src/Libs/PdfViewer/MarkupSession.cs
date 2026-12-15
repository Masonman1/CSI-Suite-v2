using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class MarkupSession
{
    private const double MinimumSize = 1;

    private bool _dragging;
    private Point _anchor;
    private Point _current;

    public void Press(Point pagePoint, Size pageSize)
    {
        _dragging = true;
        _anchor = ClampPoint(pagePoint, pageSize);
        _current = _anchor;
    }

    public void Move(Point pagePoint, Size pageSize)
    {
        if (!_dragging)
        {
            return;
        }

        _current = ClampPoint(pagePoint, pageSize);
    }

    public PdfMarkup? Draft(MarkupKind kind, int page, Color color, double thickness)
    {
        if (!_dragging)
        {
            return null;
        }

        return Create(kind, page, color, thickness);
    }

    public PdfMarkup? Release(MarkupKind kind, int page, Color color, double thickness)
    {
        if (!_dragging)
        {
            return null;
        }

        _dragging = false;
        if (!IsKept(kind, _anchor, _current))
        {
            return null;
        }

        return Create(kind, page, color, thickness);
    }

    public void Cancel()
    {
        _dragging = false;
    }

    private PdfMarkup Create(MarkupKind kind, int page, Color color, double thickness)
    {
        var start = _anchor;
        var end = _current;
        if (kind == MarkupKind.Rectangle)
        {
            start = new Point(Math.Min(_anchor.X, _current.X), Math.Min(_anchor.Y, _current.Y));
            end = new Point(Math.Max(_anchor.X, _current.X), Math.Max(_anchor.Y, _current.Y));
        }

        return new PdfMarkup(kind, page, start, end, color, thickness);
    }

    private static bool IsKept(MarkupKind kind, Point start, Point end)
    {
        var width = Math.Abs(end.X - start.X);
        var height = Math.Abs(end.Y - start.Y);
        if (kind == MarkupKind.Rectangle)
        {
            return width >= MinimumSize && height >= MinimumSize;
        }

        return Math.Sqrt((width * width) + (height * height)) >= MinimumSize;
    }

    private static Point ClampPoint(Point pagePoint, Size pageSize)
    {
        return new Point(Clamp(pagePoint.X, 0, pageSize.Width), Clamp(pagePoint.Y, 0, pageSize.Height));
    }

    private static double Clamp(double value, double min, double max)
    {
        return Math.Clamp(value, min, max);
    }
}
