using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TextBoxMarkup : IMarkup, ITextEdit
{
    private const int MinimumColumns = 8;

    private readonly TextContent _content;
    private SurfaceText _style;
    private Rect _bounds;

    public TextBoxMarkup(Point start, Point end, SurfaceText style)
    {
        _style = style;
        _content = new TextContent(string.Empty, style);
        _bounds = Frame(start, end, _content);
    }

    private TextBoxMarkup(Rect bounds, SurfaceText style, TextContent content)
    {
        _style = style;
        _content = content;
        _bounds = bounds;
    }

    internal static TextBoxMarkup Restore(Rect bounds, SurfaceText style, string text)
    {
        return new TextBoxMarkup(bounds, style, new TextContent(text, style));
    }

    public TextContent Content => _content;

    public string Text => _content.Text;

    public string FontFamily => _content.FontFamily;

    public double FontSize => _content.FontSize;

    public Color Color => _content.Color;

    public Color Fill => _style.Fill;

    public double FillOpacity => _style.FillOpacity;

    public double Thickness => _style.Thickness;

    public bool Bold => _content.Bold;

    public bool Italic => _content.Italic;

    public bool Underline => _content.Underline;

    public HorizontalAlignment HorizontalAlignment => _content.HorizontalAlignment;

    public VerticalAlignment VerticalAlignment => _content.VerticalAlignment;

    public Rect Bounds => _bounds;

    public bool HitTest(Point point)
    {
        return _bounds.Contains(point);
    }

    public bool HitsHandle(Point point)
    {
        return SurfaceHandle.TryCorner(_bounds, point, out _);
    }

    public void SetBox(Rect box)
    {
        _bounds = box;
    }

    public void FitToText(double pixelsPerDip = 1)
    {
        _bounds = _content.Fit(_bounds.Location, pixelsPerDip);
    }

    public void Translate(Vector offset)
    {
        _bounds = Rect.Offset(_bounds, offset);
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawRectangle(SurfaceFill.Brush(_style.Fill, _style.FillOpacity), BorderPen(), _bounds);
        _content.Draw(context, _bounds);
    }

    public DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        var pen = BorderPen();
        context.DrawRectangle(null, pen, _bounds);
        SurfaceHandle.DrawCorners(context, pen, _bounds);
        return group;
    }

    public TextPlacement Placement()
    {
        return _content.Placement(_bounds);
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

    private Pen BorderPen()
    {
        return new SurfaceStroke(Color, _style.Thickness).CreatePen();
    }

    private static Rect Frame(Point start, Point end, TextContent content)
    {
        var drag = new Rect(start, end);
        var measured = content.Measure();
        var width = Math.Max(drag.Width, measured.Width);
        var height = Math.Max(drag.Height, measured.Height);
        if (content.Text.Length == 0)
        {
            width = Math.Max(width, content.FontSize * MinimumColumns);
        }

        return new Rect(drag.Location, new Size(width, height));
    }
}
