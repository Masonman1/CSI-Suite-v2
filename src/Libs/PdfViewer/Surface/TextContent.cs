using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal readonly record struct TextPlacement(
    string Text,
    string FontFamily,
    double FontSize,
    Color Color,
    bool Bold,
    bool Italic,
    bool Underline,
    HorizontalAlignment HorizontalAlignment,
    VerticalAlignment VerticalAlignment,
    Rect Bounds);

internal sealed class TextContent
{
    public const double Padding = 6;

    private string _text;
    private string? _previous;

    public TextContent(string text, SurfaceText style)
        : this(text, style, style.Color)
    {
    }

    public TextContent(string text, SurfaceText style, Color color)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(style.FontFamily))
        {
            throw new ArgumentException("Font family is required.", nameof(style));
        }

        if (!SurfaceText.IsFontSize(style.FontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(style));
        }

        _text = Normalize(text);
        FontFamily = style.FontFamily;
        FontSize = style.FontSize;
        Color = color;
        Bold = style.Bold;
        Italic = style.Italic;
        Underline = style.Underline;
        HorizontalAlignment = style.HorizontalAlignment;
        VerticalAlignment = style.VerticalAlignment;
    }

    public void ApplyStyle(bool bold, bool italic, bool underline, HorizontalAlignment horizontalAlignment, VerticalAlignment verticalAlignment)
    {
        if (!SurfaceText.IsHorizontalAlignment(horizontalAlignment))
        {
            throw new ArgumentOutOfRangeException(nameof(horizontalAlignment));
        }

        if (!SurfaceText.IsVerticalAlignment(verticalAlignment))
        {
            throw new ArgumentOutOfRangeException(nameof(verticalAlignment));
        }

        Bold = bold;
        Italic = italic;
        Underline = underline;
        HorizontalAlignment = horizontalAlignment;
        VerticalAlignment = verticalAlignment;
    }

    public string Text => _text;

    public string FontFamily { get; }

    public double FontSize { get; private set; }

    public Color Color { get; private set; }

    public bool Bold { get; private set; }

    public bool Italic { get; private set; }

    public bool Underline { get; private set; }

    public HorizontalAlignment HorizontalAlignment { get; private set; }

    public VerticalAlignment VerticalAlignment { get; private set; }

    public Size Measure(double pixelsPerDip = 1)
    {
        var formatted = Format(_text, pixelsPerDip, null);
        return new Size(
            formatted.WidthIncludingTrailingWhitespace + (Padding * 2),
            formatted.Height + (Padding * 2));
    }

    public double Baseline(double pixelsPerDip = 1)
    {
        var sample = _text.Length == 0 ? "x" : _text;
        return Format(sample, pixelsPerDip, null).Baseline;
    }

    public Rect Fit(Point origin, double pixelsPerDip = 1)
    {
        var natural = Format(_text, pixelsPerDip, null);
        var textWidth = natural.WidthIncludingTrailingWhitespace;
        var textHeight = natural.Height;
        var width = textWidth + (Padding * 2);
        var height = textHeight + (Padding * 2);
        if (_text.Length == 0)
        {
            return new Rect(origin, new Size(width, height));
        }

        for (var attempt = 0; attempt < 4; attempt++)
        {
            var box = new Rect(origin, new Size(width, height));
            var inner = Inset(box);
            if (inner.Width <= 0 || inner.Height <= 0)
            {
                break;
            }

            var laid = Format(_text, pixelsPerDip, inner.Width);
            var wraps = laid.Height > textHeight;
            var wide = laid.WidthIncludingTrailingWhitespace > inner.Width;
            var tall = laid.Height > inner.Height;
            if (!wraps && !wide && !tall)
            {
                return box;
            }

            if (wraps || wide)
            {
                var extra = wide ? laid.WidthIncludingTrailingWhitespace - inner.Width : 0;
                width += extra > 0 ? extra : 1;
            }

            if (tall)
            {
                height += laid.Height - inner.Height;
            }
        }

        return new Rect(origin, new Size(width, height));
    }

    public void Draw(DrawingContext context, Rect frame, double pixelsPerDip = 1)
    {
        ArgumentNullException.ThrowIfNull(context);
        var inner = Inset(frame);
        if (inner.IsEmpty || inner.Width <= 0 || inner.Height <= 0 || _text.Length == 0)
        {
            return;
        }

        var formatted = Format(_text, pixelsPerDip, inner.Width);
        var origin = AlignedOrigin(inner, formatted);
        context.PushClip(new RectangleGeometry(inner));
        context.DrawText(formatted, origin);
        context.Pop();
    }

    public TextPlacement Placement(Rect frame)
    {
        return new TextPlacement(
            _text,
            FontFamily,
            FontSize,
            Color,
            Bold,
            Italic,
            Underline,
            HorizontalAlignment,
            VerticalAlignment,
            Inset(frame));
    }

    public void Apply(double fontSize, Color color)
    {
        if (!SurfaceText.IsFontSize(fontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(fontSize));
        }

        FontSize = fontSize;
        Color = color;
    }

    public void BeginEdit()
    {
        _previous ??= _text;
    }

    public void Commit(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _text = Normalize(text);
        _previous = null;
    }

    public void Cancel()
    {
        if (_previous is null)
        {
            return;
        }

        _text = _previous;
        _previous = null;
    }

    private Rect Inset(Rect frame)
    {
        if (frame.IsEmpty)
        {
            return Rect.Empty;
        }

        var width = Math.Max(0, frame.Width - (Padding * 2));
        var height = Math.Max(0, frame.Height - (Padding * 2));
        return new Rect(frame.X + Padding, frame.Y + Padding, width, height);
    }

    private Point AlignedOrigin(Rect inner, FormattedText formatted)
    {
        var y = inner.Top;
        if (VerticalAlignment == VerticalAlignment.Center)
        {
            y = inner.Top + ((inner.Height - formatted.Height) / 2);
        }
        else if (VerticalAlignment == VerticalAlignment.Bottom)
        {
            y = inner.Bottom - formatted.Height;
        }

        return new Point(inner.Left, y);
    }

    private FormattedText Format(string text, double pixelsPerDip, double? maxWidth)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(
                new FontFamily(FontFamily),
                Italic ? FontStyles.Italic : FontStyles.Normal,
                Bold ? FontWeights.Bold : FontWeights.Normal,
                FontStretches.Normal),
            FontSize,
            Brush(),
            Dip(pixelsPerDip));
        formatted.TextAlignment = HorizontalAlignment switch
        {
            HorizontalAlignment.Center => TextAlignment.Center,
            HorizontalAlignment.Right => TextAlignment.Right,
            _ => TextAlignment.Left
        };
        if (Underline)
        {
            formatted.SetTextDecorations(TextDecorations.Underline);
        }

        if (maxWidth is double width && width > 0 && !double.IsPositiveInfinity(width))
        {
            formatted.MaxTextWidth = width;
        }

        return formatted;
    }

    private SolidColorBrush Brush()
    {
        var brush = new SolidColorBrush(Color);
        brush.Freeze();
        return brush;
    }

    private static double Dip(double pixelsPerDip)
    {
        return pixelsPerDip > 0 && double.IsFinite(pixelsPerDip) ? pixelsPerDip : 1;
    }

    private static string Normalize(string text)
    {
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal);
    }
}
