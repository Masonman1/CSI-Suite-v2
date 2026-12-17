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

    public static readonly DependencyProperty ShowsCalloutProperty = DependencyProperty.Register(
        nameof(ShowsCallout),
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

    private Action<Color>? _colorEdited;
    private Action<double>? _thicknessEdited;
    private Action<double>? _opacityEdited;
    private Action<ArrowEnds>? _endsEdited;
    private Action<ArrowHead>? _headEdited;
    private Action<double>? _headSizeEdited;
    private Action<double>? _fontSizeEdited;
    private Action<CloudShape>? _shapeEdited;
    private bool _push;

    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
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

    public bool ShowsCallout
    {
        get => (bool)GetValue(ShowsCalloutProperty);
        set => SetValue(ShowsCalloutProperty, value);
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

    internal void Bind(
        Action<Color> colorEdited,
        Action<double> thicknessEdited,
        Action<double> opacityEdited,
        Action<ArrowEnds> endsEdited,
        Action<ArrowHead> headEdited,
        Action<double> headSizeEdited,
        Action<double> fontSizeEdited,
        Action<CloudShape> shapeEdited)
    {
        ArgumentNullException.ThrowIfNull(colorEdited);
        ArgumentNullException.ThrowIfNull(thicknessEdited);
        ArgumentNullException.ThrowIfNull(opacityEdited);
        ArgumentNullException.ThrowIfNull(endsEdited);
        ArgumentNullException.ThrowIfNull(headEdited);
        ArgumentNullException.ThrowIfNull(headSizeEdited);
        ArgumentNullException.ThrowIfNull(fontSizeEdited);
        ArgumentNullException.ThrowIfNull(shapeEdited);
        _colorEdited = colorEdited;
        _thicknessEdited = thicknessEdited;
        _opacityEdited = opacityEdited;
        _endsEdited = endsEdited;
        _headEdited = headEdited;
        _headSizeEdited = headSizeEdited;
        _fontSizeEdited = fontSizeEdited;
        _shapeEdited = shapeEdited;
    }

    internal void Push(
        Color color,
        double thickness,
        double opacity,
        bool showsArrow,
        ArrowEnds ends,
        ArrowHead head,
        double headSize,
        bool showsCallout,
        double fontSize,
        bool showsCloud,
        CloudShape shape,
        bool showsStroke)
    {
        _push = true;
        try
        {
            SetCurrentValue(ColorProperty, color);
            SetCurrentValue(ThicknessProperty, thickness);
            SetCurrentValue(OpacityProperty, opacity);
            SetValue(ShowsArrowProperty, showsArrow);
            SetCurrentValue(EndsProperty, ends);
            SetCurrentValue(HeadProperty, head);
            SetCurrentValue(HeadSizeProperty, headSize);
            SetValue(ShowsCalloutProperty, showsCallout);
            SetCurrentValue(FontSizeProperty, fontSize);
            SetValue(ShowsCloudProperty, showsCloud);
            SetCurrentValue(ShapeProperty, shape);
            SetValue(ShowsStrokeProperty, showsStroke);
            SetValue(SwatchPropertyKey, Brush(color));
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
