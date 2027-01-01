using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TypewriterMarkup : TextStyleMarkup, IMarkup, ITextEdit
{
    private const int MinimumColumns = 8;
    private const double BorderThickness = 1;

    public TypewriterMarkup(Point insertion, SurfaceText style)
        : base(style)
    {
        Insertion = insertion;
    }

    internal static TypewriterMarkup Restore(Point insertion, SurfaceText style, string text)
    {
        var markup = new TypewriterMarkup(insertion, style);
        markup.Commit(text);
        return markup;
    }

    public Point Insertion { get; private set; }

    public Rect Bounds
    {
        get
        {
            var measured = Content.Measure();
            var width = measured.Width;
            var height = measured.Height;
            if (Content.Text.Length == 0)
            {
                width = Math.Max(width, Content.FontSize * MinimumColumns);
                var line = new TextContent("x", Style).Measure();
                height = Math.Max(height, line.Height);
            }

            return new Rect(
                Insertion.X - TextContent.Padding,
                Insertion.Y - Content.Baseline() - TextContent.Padding,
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
        Content.Draw(context, Bounds);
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
        return Content.Placement(Bounds);
    }

    public void Apply(double fontSize, Color color)
    {
        Style = new SurfaceText
        {
            FontFamily = Style.FontFamily,
            FontSize = fontSize,
            Color = color,
            Bold = Style.Bold,
            Italic = Style.Italic,
            Underline = Style.Underline,
            HorizontalAlignment = Style.HorizontalAlignment,
            VerticalAlignment = Style.VerticalAlignment,
            Fill = Style.Fill,
            FillOpacity = Style.FillOpacity,
            Thickness = Style.Thickness,
            Border = Style.Border
        };
        Content.Apply(fontSize, color);
    }

    private Pen Hairline()
    {
        return new SurfaceStroke(Color, BorderThickness).CreatePen();
    }
}
