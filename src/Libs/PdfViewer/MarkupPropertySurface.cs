using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

public sealed class MarkupPropertySurface : DependencyObject
{
    public static readonly double OpacityMinimum = PdfMarkup.MinimumOpacity;
    public static readonly double OpacityMaximum = PdfMarkup.MaximumOpacity;

    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(Colors.Black, OnColorChanged));

    public static readonly DependencyProperty TextColorProperty = DependencyProperty.Register(
        nameof(TextColor),
        typeof(Color),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(Colors.Black, OnTextColorChanged));

    public static readonly DependencyProperty FillColorProperty = DependencyProperty.Register(
        nameof(FillColor),
        typeof(Color),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(Colors.Transparent, OnFillColorChanged));

    public static readonly DependencyProperty FillOpacityProperty = DependencyProperty.Register(
        nameof(FillOpacity),
        typeof(double),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(0d, OnFillOpacityChanged, CoerceFillOpacity));

    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
        nameof(Thickness),
        typeof(double),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(MarkupMode.DefaultThickness, OnThicknessChanged, CoerceThickness));

    public static readonly DependencyProperty OpacityProperty = DependencyProperty.Register(
        nameof(Opacity),
        typeof(double),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(PdfMarkup.MaximumOpacity, OnOpacityChanged, CoerceOpacity));

    public static readonly DependencyProperty ShowsArrowProperty = DependencyProperty.Register(
        nameof(ShowsArrow),
        typeof(bool),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(false));

    public static readonly DependencyProperty ShowsTextProperty = DependencyProperty.Register(
        nameof(ShowsText),
        typeof(bool),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(false));

    public static readonly DependencyProperty ShowsCloudProperty = DependencyProperty.Register(
        nameof(ShowsCloud),
        typeof(bool),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(false));

    public static readonly DependencyProperty ShowsStrokeProperty = DependencyProperty.Register(
        nameof(ShowsStroke),
        typeof(bool),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(true));

    public static readonly DependencyProperty ShowsOpacityProperty = DependencyProperty.Register(
        nameof(ShowsOpacity),
        typeof(bool),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(false));

    public static readonly DependencyProperty ShowsFillProperty = DependencyProperty.Register(
        nameof(ShowsFill),
        typeof(bool),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(false));

    public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(
        nameof(Shape),
        typeof(CloudShape),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(CloudShape.Rectangular, OnShapeChanged));

    public static readonly DependencyProperty FontSizeProperty = DependencyProperty.Register(
        nameof(FontSize),
        typeof(double),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(TextMarkup.DefaultFontSize, OnFontSizeChanged, CoerceFontSize));

    public static readonly DependencyProperty FontFamilyProperty = DependencyProperty.Register(
        nameof(FontFamily),
        typeof(string),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(TextStyle.Default.FontFamily, OnStyleChanged, CoerceFontFamily));

    public static readonly DependencyProperty BoldProperty = DependencyProperty.Register(
        nameof(Bold),
        typeof(bool),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(false, OnStyleChanged));

    public static readonly DependencyProperty ItalicProperty = DependencyProperty.Register(
        nameof(Italic),
        typeof(bool),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(false, OnStyleChanged));

    public static readonly DependencyProperty UnderlineProperty = DependencyProperty.Register(
        nameof(Underline),
        typeof(bool),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(false, OnStyleChanged));

    public static readonly DependencyProperty AlignmentProperty = DependencyProperty.Register(
        nameof(Alignment),
        typeof(TextAlignment),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(TextAlignment.Left, OnStyleChanged, CoerceAlignment));

    public static readonly DependencyProperty EndsProperty = DependencyProperty.Register(
        nameof(Ends),
        typeof(ArrowEnds),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(ArrowEnds.End, OnEndsChanged));

    public static readonly DependencyProperty HeadProperty = DependencyProperty.Register(
        nameof(Head),
        typeof(ArrowHead),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(ArrowHead.Filled, OnHeadChanged));

    public static readonly DependencyProperty HeadSizeProperty = DependencyProperty.Register(
        nameof(HeadSize),
        typeof(double),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(ArrowEnd.DefaultSize, OnHeadSizeChanged, CoerceHeadSize));

    private static readonly DependencyPropertyKey SwatchPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Swatch),
        typeof(Brush),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(Brush(Colors.Black)));

    public static readonly DependencyProperty SwatchProperty = SwatchPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey TextSwatchPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(TextSwatch),
        typeof(Brush),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(Brush(Colors.Black)));

    public static readonly DependencyProperty TextSwatchProperty = TextSwatchPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey FillSwatchPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(FillSwatch),
        typeof(Brush),
        typeof(MarkupPropertySurface),
        new PropertyMetadata(Brush(Colors.Transparent)));

    public static readonly DependencyProperty FillSwatchProperty = FillSwatchPropertyKey.DependencyProperty;

    private Action<Color>? _colorEdited;
    private Action<Color>? _textColorEdited;
    private Action<Color>? _fillColorEdited;
    private Action<double>? _fillOpacityEdited;
    private Action<double>? _thicknessEdited;
    private Action<double>? _opacityEdited;
    private Action<ArrowEnds>? _endsEdited;
    private Action<ArrowHead>? _headEdited;
    private Action<double>? _headSizeEdited;
    private Action<double>? _fontSizeEdited;
    private Action<TextStyle>? _styleEdited;
    private Action<CloudShape>? _shapeEdited;
    private bool _push;

    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    public Color FillColor
    {
        get => (Color)GetValue(FillColorProperty);
        set => SetValue(FillColorProperty, value);
    }

    public double FillOpacity
    {
        get => (double)GetValue(FillOpacityProperty);
        set => SetValue(FillOpacityProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public double Opacity
    {
        get => (double)GetValue(OpacityProperty);
        set => SetValue(OpacityProperty, value);
    }

    public bool ShowsArrow
    {
        get => (bool)GetValue(ShowsArrowProperty);
        set => SetValue(ShowsArrowProperty, value);
    }

    public bool ShowsText
    {
        get => (bool)GetValue(ShowsTextProperty);
        set => SetValue(ShowsTextProperty, value);
    }

    public bool ShowsCloud
    {
        get => (bool)GetValue(ShowsCloudProperty);
        set => SetValue(ShowsCloudProperty, value);
    }

    public bool ShowsStroke
    {
        get => (bool)GetValue(ShowsStrokeProperty);
        set => SetValue(ShowsStrokeProperty, value);
    }

    public bool ShowsOpacity
    {
        get => (bool)GetValue(ShowsOpacityProperty);
        set => SetValue(ShowsOpacityProperty, value);
    }

    public bool ShowsFill
    {
        get => (bool)GetValue(ShowsFillProperty);
        set => SetValue(ShowsFillProperty, value);
    }

    public CloudShape Shape
    {
        get => (CloudShape)GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public string FontFamily
    {
        get => (string)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public bool Bold
    {
        get => (bool)GetValue(BoldProperty);
        set => SetValue(BoldProperty, value);
    }

    public bool Italic
    {
        get => (bool)GetValue(ItalicProperty);
        set => SetValue(ItalicProperty, value);
    }

    public bool Underline
    {
        get => (bool)GetValue(UnderlineProperty);
        set => SetValue(UnderlineProperty, value);
    }

    public TextAlignment Alignment
    {
        get => (TextAlignment)GetValue(AlignmentProperty);
        set => SetValue(AlignmentProperty, value);
    }

    internal TextStyle Style => new(FontFamily, Bold, Italic, Underline, Alignment);

    public ArrowEnds Ends
    {
        get => (ArrowEnds)GetValue(EndsProperty);
        set => SetValue(EndsProperty, value);
    }

    public ArrowHead Head
    {
        get => (ArrowHead)GetValue(HeadProperty);
        set => SetValue(HeadProperty, value);
    }

    public double HeadSize
    {
        get => (double)GetValue(HeadSizeProperty);
        set => SetValue(HeadSizeProperty, value);
    }

    public Brush Swatch => (Brush)GetValue(SwatchProperty);

    public Brush TextSwatch => (Brush)GetValue(TextSwatchProperty);

    public Brush FillSwatch => (Brush)GetValue(FillSwatchProperty);

    internal void Bind(
        Action<Color> colorEdited,
        Action<double> thicknessEdited,
        Action<double> opacityEdited,
        Action<ArrowEnds> endsEdited,
        Action<ArrowHead> headEdited,
        Action<double> headSizeEdited,
        Action<double> fontSizeEdited,
        Action<CloudShape> shapeEdited,
        Action<TextStyle> styleEdited,
        Action<Color> textColorEdited,
        Action<Color> fillColorEdited,
        Action<double> fillOpacityEdited)
    {
        ArgumentNullException.ThrowIfNull(colorEdited);
        ArgumentNullException.ThrowIfNull(thicknessEdited);
        ArgumentNullException.ThrowIfNull(opacityEdited);
        ArgumentNullException.ThrowIfNull(endsEdited);
        ArgumentNullException.ThrowIfNull(headEdited);
        ArgumentNullException.ThrowIfNull(headSizeEdited);
        ArgumentNullException.ThrowIfNull(fontSizeEdited);
        ArgumentNullException.ThrowIfNull(shapeEdited);
        ArgumentNullException.ThrowIfNull(styleEdited);
        ArgumentNullException.ThrowIfNull(textColorEdited);
        ArgumentNullException.ThrowIfNull(fillColorEdited);
        ArgumentNullException.ThrowIfNull(fillOpacityEdited);
        _colorEdited = colorEdited;
        _textColorEdited = textColorEdited;
        _fillColorEdited = fillColorEdited;
        _fillOpacityEdited = fillOpacityEdited;
        _thicknessEdited = thicknessEdited;
        _opacityEdited = opacityEdited;
        _endsEdited = endsEdited;
        _headEdited = headEdited;
        _headSizeEdited = headSizeEdited;
        _fontSizeEdited = fontSizeEdited;
        _shapeEdited = shapeEdited;
        _styleEdited = styleEdited;
    }

    internal void Push(
        Color color,
        double thickness,
        double opacity,
        bool showsArrow,
        ArrowEnds ends,
        ArrowHead head,
        double headSize,
        bool showsText,
        double fontSize,
        TextStyle style,
        bool showsCloud,
        CloudShape shape,
        bool showsStroke,
        bool showsOpacity,
        bool showsFill,
        Color textColor,
        Color fillColor,
        double fillOpacity)
    {
        _push = true;
        try
        {
            SetCurrentValue(ColorProperty, color);
            SetCurrentValue(TextColorProperty, textColor);
            SetCurrentValue(FillColorProperty, fillColor);
            SetCurrentValue(FillOpacityProperty, fillOpacity);
            SetCurrentValue(ThicknessProperty, thickness);
            SetCurrentValue(OpacityProperty, opacity);
            SetValue(ShowsArrowProperty, showsArrow);
            SetCurrentValue(EndsProperty, ends);
            SetCurrentValue(HeadProperty, head);
            SetCurrentValue(HeadSizeProperty, headSize);
            SetValue(ShowsTextProperty, showsText);
            SetCurrentValue(FontSizeProperty, fontSize);
            SetCurrentValue(FontFamilyProperty, style.FontFamily);
            SetCurrentValue(BoldProperty, style.Bold);
            SetCurrentValue(ItalicProperty, style.Italic);
            SetCurrentValue(UnderlineProperty, style.Underline);
            SetCurrentValue(AlignmentProperty, style.Alignment);
            SetValue(ShowsCloudProperty, showsCloud);
            SetCurrentValue(ShapeProperty, shape);
            SetValue(ShowsStrokeProperty, showsStroke);
            SetValue(ShowsOpacityProperty, showsOpacity);
            SetValue(ShowsFillProperty, showsFill);
            SetValue(SwatchPropertyKey, Brush(color));
            SetValue(TextSwatchPropertyKey, Brush(textColor));
            SetValue(FillSwatchPropertyKey, Brush(fillColor));
        }
        finally
        {
            _push = false;
        }
    }

    private static void OnColorChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        var color = (Color)e.NewValue;
        surface.SetValue(SwatchPropertyKey, Brush(color));
        surface._colorEdited?.Invoke(color);
    }

    private static void OnTextColorChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        var color = (Color)e.NewValue;
        surface.SetValue(TextSwatchPropertyKey, Brush(color));
        surface._textColorEdited?.Invoke(color);
    }

    private static void OnFillColorChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        var color = (Color)e.NewValue;
        surface.SetValue(FillSwatchPropertyKey, Brush(color));
        surface._fillColorEdited?.Invoke(color);
    }

    private static void OnFillOpacityChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        surface._fillOpacityEdited?.Invoke((double)e.NewValue);
    }

    private static void OnThicknessChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        surface._thicknessEdited?.Invoke((double)e.NewValue);
    }

    private static void OnOpacityChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        surface._opacityEdited?.Invoke((double)e.NewValue);
    }

    private static void OnEndsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        surface._endsEdited?.Invoke((ArrowEnds)e.NewValue);
    }

    private static void OnHeadChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        surface._headEdited?.Invoke((ArrowHead)e.NewValue);
    }

    private static void OnHeadSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        surface._headSizeEdited?.Invoke((double)e.NewValue);
    }

    private static void OnStyleChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        surface._styleEdited?.Invoke(surface.Style);
    }

    private static void OnFontSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        surface._fontSizeEdited?.Invoke((double)e.NewValue);
    }

    private static void OnShapeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var surface = (MarkupPropertySurface)sender;
        if (surface._push)
        {
            return;
        }

        surface._shapeEdited?.Invoke((CloudShape)e.NewValue);
    }

    private static object CoerceThickness(DependencyObject sender, object baseValue)
    {
        var value = (double)baseValue;
        if (!PdfMarkup.IsThickness(value))
        {
            return sender.GetValue(ThicknessProperty);
        }

        var whole = Whole(value);
        return PdfMarkup.IsThickness(whole) ? whole : sender.GetValue(ThicknessProperty);
    }

    private static object CoerceOpacity(DependencyObject sender, object baseValue)
    {
        var value = (double)baseValue;
        if (!PdfMarkup.IsOpacity(value))
        {
            return sender.GetValue(OpacityProperty);
        }

        var whole = Whole(value);
        return PdfMarkup.IsOpacity(whole) ? whole : sender.GetValue(OpacityProperty);
    }

    private static object CoerceFillOpacity(DependencyObject sender, object baseValue)
    {
        var value = (double)baseValue;
        if (!PdfMarkup.IsOpacity(value))
        {
            return sender.GetValue(FillOpacityProperty);
        }

        var whole = Whole(value);
        return PdfMarkup.IsOpacity(whole) ? whole : sender.GetValue(FillOpacityProperty);
    }

    private static object CoerceHeadSize(DependencyObject sender, object baseValue)
    {
        var value = (double)baseValue;
        if (!ArrowEnd.IsSize(value))
        {
            return sender.GetValue(HeadSizeProperty);
        }

        var whole = Whole(value);
        return ArrowEnd.IsSize(whole) ? whole : sender.GetValue(HeadSizeProperty);
    }

    private static object CoerceFontSize(DependencyObject sender, object baseValue)
    {
        var value = (double)baseValue;
        if (!TextMarkup.IsFontSize(value))
        {
            return sender.GetValue(FontSizeProperty);
        }

        var whole = Whole(value);
        return TextMarkup.IsFontSize(whole) ? whole : sender.GetValue(FontSizeProperty);
    }

    private static object CoerceFontFamily(DependencyObject sender, object baseValue)
    {
        if (baseValue is not string value || string.IsNullOrWhiteSpace(value))
        {
            return sender.GetValue(FontFamilyProperty);
        }

        return value;
    }

    private static object CoerceAlignment(DependencyObject sender, object baseValue)
    {
        if (baseValue is not TextAlignment alignment || !TextStyle.IsAlignment(alignment))
        {
            return sender.GetValue(AlignmentProperty);
        }

        return alignment;
    }

    private static double Whole(double value)
    {
        return Math.Round(value, MidpointRounding.AwayFromZero);
    }

    private static Brush Brush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
