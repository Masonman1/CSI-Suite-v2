using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TextMarkupSession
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

    public TextMarkup? Draft(TextMarkupKind kind, int page, Color color, double fontSize)
    {
        if (!_dragging || kind != TextMarkupKind.TextBox)
        {
            return null;
        }

        var (start, end) = Box(_anchor, _current);
        return new TextMarkup(kind, page, start, end, string.Empty, fontSize, color);
    }

    public TextMarkup? Release(TextMarkupKind kind, int page, Color color, double fontSize)
    {
        if (!_dragging)
        {
            return null;
        }

        _dragging = false;
        if (kind == TextMarkupKind.Typewriter)
        {
            return new TextMarkup(kind, page, _anchor, _anchor, string.Empty, fontSize, color);
        }

        if (!IsKept(_anchor, _current))
        {
            return null;
        }

        var (start, end) = Box(_anchor, _current);
        return new TextMarkup(kind, page, start, end, string.Empty, fontSize, color);
    }

    public void Cancel()
    {
        _dragging = false;
    }

    private static bool IsKept(Point start, Point end)
    {
        return Math.Abs(end.X - start.X) >= MinimumSize && Math.Abs(end.Y - start.Y) >= MinimumSize;
    }

    private static (Point Start, Point End) Box(Point anchor, Point current)
    {
        var start = new Point(Math.Min(anchor.X, current.X), Math.Min(anchor.Y, current.Y));
        var end = new Point(Math.Max(anchor.X, current.X), Math.Max(anchor.Y, current.Y));
        return (start, end);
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
