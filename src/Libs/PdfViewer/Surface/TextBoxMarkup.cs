using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TextBoxMarkup : TextStyleMarkup, IMarkup, ITextEdit, IFilledMarkup
{
    private const int MinimumColumns = 8;

    private Rect _bounds;
    private bool _editing;

    public TextBoxMarkup(Point start, Point end, SurfaceText style)
        : base(style)
    {
        _bounds = Frame(start, end, Content);
    }

    private TextBoxMarkup(Rect bounds, SurfaceText style, TextContent content)
        : base(style, content)
    {
        _bounds = bounds;
    }

    internal static TextBoxMarkup Restore(Rect bounds, SurfaceText style, string text)
    {
        return new TextBoxMarkup(bounds, style, new TextContent(text, style));
    }

    public Color Fill => Style.Fill;

    public double FillOpacity => Style.FillOpacity;

    public Color Border => Style.Border;

    public double Thickness => Style.Thickness;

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
        _bounds = Content.Fit(_bounds.Location, pixelsPerDip);
    }

    public void Translate(Vector offset)
    {
        _bounds = Rect.Offset(_bounds, offset);
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawRectangle(SurfaceFill.Brush(Style.Fill, Style.FillOpacity), BorderPen(), _bounds);
        if (!_editing)
        {
            Content.Draw(context, _bounds);
        }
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
        return Content.Placement(_bounds);
    }

    public void Apply(double fontSize, Color color)
    {
        Content.Apply(fontSize, color);
    }

    public void ApplyFill(Color fill, double fillOpacity)
    {
        Style = new SurfaceText
        {
            FontFamily = Style.FontFamily,
            FontSize = Content.FontSize,
            Color = Content.Color,
            Bold = Content.Bold,
            Italic = Content.Italic,
            Underline = Content.Underline,
            HorizontalAlignment = Content.HorizontalAlignment,
            VerticalAlignment = Content.VerticalAlignment,
            Fill = fill,
            FillOpacity = fillOpacity,
            Thickness = Style.Thickness,
            Border = Style.Border
        };
    }

    public void ApplyBorder(Color border)
    {
        Style = new SurfaceText
        {
            FontFamily = Style.FontFamily,
            FontSize = Content.FontSize,
            Color = Content.Color,
            Bold = Content.Bold,
            Italic = Content.Italic,
            Underline = Content.Underline,
            HorizontalAlignment = Content.HorizontalAlignment,
            VerticalAlignment = Content.VerticalAlignment,
            Fill = Style.Fill,
            FillOpacity = Style.FillOpacity,
            Thickness = Style.Thickness,
            Border = border
        };
    }

    public void ApplyThickness(double thickness)
    {
        Style = new SurfaceText
        {
            FontFamily = Style.FontFamily,
            FontSize = Content.FontSize,
            Color = Content.Color,
            Bold = Content.Bold,
            Italic = Content.Italic,
            Underline = Content.Underline,
            HorizontalAlignment = Content.HorizontalAlignment,
            VerticalAlignment = Content.VerticalAlignment,
            Fill = Style.Fill,
            FillOpacity = Style.FillOpacity,
            Thickness = thickness,
            Border = Style.Border
        };
    }

    public override void BeginEdit()
    {
        _editing = true;
        base.BeginEdit();
    }

    public override void Commit(string text)
    {
        _editing = false;
        base.Commit(text);
    }

    public override void Cancel()
    {
        _editing = false;
        base.Cancel();
    }

    private Pen BorderPen()
    {
        return new SurfaceStroke(Style.Border, Style.Thickness).CreatePen();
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
