using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TypewriterMarkup : IMarkup, ITextEdit
{
    private const int MinimumColumns = 8;
    private const double BorderThickness = 1;

    private readonly TextContent _content;
    private SurfaceText _style;

    public TypewriterMarkup(Point insertion, SurfaceText style)
    {
        Insertion = insertion;
        _style = style;
        _content = new TextContent(string.Empty, style);
    }

    internal static TypewriterMarkup Restore(Point insertion, SurfaceText style, string text)
    {
        var markup = new TypewriterMarkup(insertion, style);
        markup.Commit(text);
        return markup;
    }

    public Point Insertion { get; private set; }

    public TextContent Content => _content;

    public string Text => _content.Text;

    public string FontFamily => _content.FontFamily;

    public double FontSize => _content.FontSize;

    public Color Color => _content.Color;

    public Rect Bounds
    {
        get
        {
            var measured = _content.Measure();
            var width = measured.Width;
            var height = measured.Height;
            if (_content.Text.Length == 0)
            {
                width = Math.Max(width, _content.FontSize * MinimumColumns);
                var line = new TextContent("x", _style).Measure();
                height = Math.Max(height, line.Height);
            }

            return new Rect(
                Insertion.X - TextContent.Padding,
                Insertion.Y - _content.Baseline() - TextContent.Padding,
                width,
                height);
        }
    }

    public bool HitTest(Point point)
    {
        return Bounds.Contains(point);
    }

    public bool HitsHandle(Point point)
    {
        return false;
    }

    public void Translate(Vector offset)
    {
        Insertion += offset;
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _content.Draw(context, Bounds);
    }

    public DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        context.DrawRectangle(null, Hairline(), Bounds);
        return group;
    }

    public TextPlacement Placement()
    {
        return _content.Placement(Bounds);
    }

    public void Apply(double fontSize, Color color)
    {
        _style = new SurfaceText(
            _style.FontFamily,
            fontSize,
            color,
            _style.Bold,
            _style.Italic,
            _style.Underline,
            _style.HorizontalAlignment,
            _style.VerticalAlignment,
            _style.Fill,
            _style.FillOpacity,
            _style.Thickness);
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

    private Pen Hairline()
    {
        return new SurfaceStroke(Color, BorderThickness).CreatePen();
    }
}
