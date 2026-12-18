using System.Windows;
using System.Windows.Media;

namespace PdfViewer.Surface;

internal sealed class CalloutMarkup : IMarkup, ITextEdit
{
    private const double BoxColumns = 12;
    private const double BoxRows = 4;
    private const double LeaderTolerance = 4;
    private const double HeadLength = 10;

    private readonly TextContent _content;
    private readonly List<Point> _tips = [];
    private Rect _box;
    private Color _border;
    private Color _fill;
    private double _fillOpacity;

    private CalloutMarkup(Rect box, IReadOnlyList<Point> tips, SurfaceText style, SurfaceCallout appearance)
    {
        if (tips.Count == 0)
        {
            throw new ArgumentException("A callout needs a leader.", nameof(tips));
        }

        _box = box;
        _tips.AddRange(tips);
        _border = appearance.Border;
        _fill = appearance.Fill;
        _fillOpacity = appearance.FillOpacity;
        _content = new TextContent(string.Empty, style.FontFamily, style.FontSize, appearance.Text);
    }

    public TextContent Content => _content;

    public string Text => _content.Text;

    public string FontFamily => _content.FontFamily;

    public double FontSize => _content.FontSize;

    public Color Color => _content.Color;

    public Color BorderColor => _border;

    public Color FillColor => _fill;

    public double FillOpacity => _fillOpacity;

    public SurfaceCallout Appearance => new(_border, Color, _fill, _fillOpacity);

    public Rect Box => _box;

    public int LeaderCount => _tips.Count;

    public Rect Bounds
    {
        get
        {
            var bounds = _box;
            foreach (var tip in _tips)
            {
                bounds.Union(tip);
            }

            return bounds;
        }
    }

    public static CalloutMarkup Create(Point boxOrigin, Point tip, SurfaceText style, SurfaceCallout appearance)
    {
        var box = new Rect(boxOrigin, new Size(style.FontSize * BoxColumns, style.FontSize * BoxRows));
        return new CalloutMarkup(box, [tip], style, appearance);
    }

    internal static CalloutMarkup Restore(Rect box, IReadOnlyList<Point> tips, SurfaceText style, SurfaceCallout appearance, string text)
    {
        var markup = new CalloutMarkup(box, tips, style, appearance);
        markup.Commit(text);
        return markup;
    }

    public Point LeaderTip(int index)
    {
        return _tips[index];
    }

    public Point LeaderEnd(int index)
    {
        return Attachment(index);
    }

    public void AddLeader(Point tip)
    {
        _tips.Add(tip);
    }

    public bool DeleteLeader(int index)
    {
        if (_tips.Count < 2 || index < 0 || index >= _tips.Count)
        {
            return false;
        }

        _tips.RemoveAt(index);
        return true;
    }

    public void MoveTip(int index, Point tip)
    {
        _tips[index] = tip;
    }

    public bool TryTipHandle(Point point, out int index)
    {
        for (var i = 0; i < _tips.Count; i++)
        {
            if (SurfaceHandle.Contains(_tips[i], point))
            {
                index = i;
                return true;
            }
        }

        index = -1;
        return false;
    }

    public bool HitsLeader(Point point, out int index)
    {
        for (var i = 0; i < _tips.Count; i++)
        {
            if (SurfaceSegment.Hits(_tips[i], Attachment(i), point, LeaderTolerance))
            {
                index = i;
                return true;
            }
        }

        index = -1;
        return false;
    }

    public bool HitTest(Point point)
    {
        return _box.Contains(point) || HitsLeader(point, out _) || HitsHandle(point);
    }

    public bool HitsHandle(Point point)
    {
        if (TryTipHandle(point, out _))
        {
            return true;
        }

        return SurfaceHandle.TryCorner(_box, point, out _);
    }

    public void SetBox(Rect box)
    {
        _box = box;
    }

    public void FitToText(double pixelsPerDip = 1)
    {
        _box = _content.Fit(_box.Location, pixelsPerDip);
    }

    public void ApplyAppearance(SurfaceCallout appearance)
    {
        _border = appearance.Border;
        _fill = appearance.Fill;
        _fillOpacity = appearance.FillOpacity;
        _content.Apply(FontSize, appearance.Text);
    }

    public void Translate(Vector offset)
    {
        _box = Rect.Offset(_box, offset);
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var pen = BorderPen();
        for (var index = 0; index < _tips.Count; index++)
        {
            DrawLeader(context, pen, _tips[index], Attachment(index));
        }

        context.DrawRectangle(FillBrush(), pen, _box);
        _content.Draw(context, _box);
    }

    public DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        var pen = BorderPen();
        context.DrawRectangle(null, pen, _box);
        SurfaceHandle.DrawCorners(context, pen, _box);
        foreach (var tip in _tips)
        {
            SurfaceHandle.Draw(context, pen, tip);
        }

        return group;
    }

    public TextPlacement Placement()
    {
        return _content.Placement(_box);
    }

    public void Apply(double fontSize, Color color)
    {
        _content.Apply(fontSize, color);
    }

    public void BeginEdit()
    {
        _content.BeginEdit();
    }

    public void Commit(string text)
    {
        _content.Commit(text);
    }

    public void Cancel()
    {
        _content.Cancel();
    }

    private Point Attachment(int index)
    {
        var box = _box;
        var tip = _tips[index];
        var centerX = box.Left + (box.Width / 2);
        var centerY = box.Top + (box.Height / 2);
        var dx = tip.X - centerX;
        var dy = tip.Y - centerY;
        if (dx == 0 && dy == 0)
        {
            return new Point(centerX, centerY);
        }

        var scale = double.PositiveInfinity;
        if (dx != 0)
        {
            var edge = dx > 0 ? box.Right : box.Left;
            var tx = (edge - centerX) / dx;
            if (tx > 0)
            {
                scale = Math.Min(scale, tx);
            }
        }

        if (dy != 0)
        {
            var edge = dy > 0 ? box.Bottom : box.Top;
            var ty = (edge - centerY) / dy;
            if (ty > 0)
            {
                scale = Math.Min(scale, ty);
            }
        }

        return new Point(centerX + (dx * scale), centerY + (dy * scale));
    }

    private Pen BorderPen()
    {
        return new SurfaceStroke(_border, SurfaceStroke.FallbackThickness).CreatePen();
    }

    private Brush? FillBrush()
    {
        if (_fill.A == 0 || _fillOpacity <= 0)
        {
            return null;
        }

        var brush = new SolidColorBrush(_fill) { Opacity = _fillOpacity / SurfaceCallout.MaximumOpacity };
        brush.Freeze();
        return brush;
    }

    private static void DrawLeader(DrawingContext context, Pen pen, Point tip, Point end)
    {
        context.DrawLine(pen, end, tip);
        var direction = tip - end;
        if (direction.Length < 1)
        {
            return;
        }

        direction.Normalize();
        var normal = new Vector(-direction.Y, direction.X);
        var back = tip - (direction * HeadLength);
        var left = back + (normal * (HeadLength / 2));
        var right = back - (normal * (HeadLength / 2));
        var geometry = new StreamGeometry();
        using (var figure = geometry.Open())
        {
            figure.BeginFigure(tip, true, true);
            figure.LineTo(left, true, false);
            figure.LineTo(right, true, false);
        }

        geometry.Freeze();
        context.DrawGeometry(pen.Brush, null, geometry);
    }
}
