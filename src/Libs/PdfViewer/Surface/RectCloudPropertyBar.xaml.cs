using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer.Surface;

public partial class RectCloudPropertyBar : UserControl
{
    private readonly Brush _rectCloudColorBorder;
    private readonly Brush _rectCloudFillColorBorder;
    private Action? _rectCloudColorClicked;
    private Action? _rectCloudThicknessLostFocus;
    private Action? _rectCloudFillColorClicked;
    private Action? _rectCloudFillOpacityLostFocus;
    private Action? _rectCloudScallopLostFocus;
    private Action? _rectCloudInvertClicked;
    private Action? _rectCloudRectangleClicked;

    public RectCloudPropertyBar()
    {
        InitializeComponent();
        _rectCloudColorBorder = ColorSwatch.BorderBrush;
        _rectCloudFillColorBorder = FillColorSwatch.BorderBrush;
        PropertyNumericEnter.Attach(ThicknessBox);
        PropertyTextSelect.Attach(ThicknessBox);
        PropertyNumericEnter.Attach(FillOpacityBox);
        PropertyTextSelect.Attach(FillOpacityBox);
        PropertyNumericEnter.Attach(ScallopBox);
        PropertyTextSelect.Attach(ScallopBox);
    }

    internal string ThicknessText => ThicknessBox.Text;

    internal string FillOpacityText => FillOpacityBox.Text;

    internal string ScallopText => ScallopBox.Text;

    internal void Attach(
        Action colorClicked,
        Action thicknessLostFocus,
        Action fillColorClicked,
        Action fillOpacityLostFocus,
        Action scallopLostFocus,
        Action invertClicked,
        Action rectangleClicked)
    {
        ArgumentNullException.ThrowIfNull(colorClicked);
        ArgumentNullException.ThrowIfNull(thicknessLostFocus);
        ArgumentNullException.ThrowIfNull(fillColorClicked);
        ArgumentNullException.ThrowIfNull(fillOpacityLostFocus);
        ArgumentNullException.ThrowIfNull(scallopLostFocus);
        ArgumentNullException.ThrowIfNull(invertClicked);
        ArgumentNullException.ThrowIfNull(rectangleClicked);
        _rectCloudColorClicked = colorClicked;
        _rectCloudThicknessLostFocus = thicknessLostFocus;
        _rectCloudFillColorClicked = fillColorClicked;
        _rectCloudFillOpacityLostFocus = fillOpacityLostFocus;
        _rectCloudScallopLostFocus = scallopLostFocus;
        _rectCloudInvertClicked = invertClicked;
        _rectCloudRectangleClicked = rectangleClicked;
        ColorSwatch.Click += OnRectCloudColor;
        ThicknessBox.LostFocus += OnRectCloudThickness;
        FillColorSwatch.Click += OnRectCloudFillColor;
        FillOpacityBox.LostFocus += OnRectCloudFillOpacity;
        ScallopBox.LostFocus += OnRectCloudScallop;
        InvertButton.Click += OnRectCloudInvert;
        RectangleToggle.Click += OnRectCloudRectangle;
    }

    internal void ShowStroke(Color color, double thickness)
    {
        ShowRectCloudColor(color);
        ThicknessBox.Text = InvariantNumber.Text(thickness);
    }

    internal void ShowFill(Color fill, double opacity)
    {
        PropertyBarColor.Show(FillColorSwatch, FillColorSwatchTransparentMark, _rectCloudFillColorBorder, fill);
        FillOpacityBox.Text = InvariantNumber.Text(opacity);
    }

    internal void ShowScallop(bool showScallop, double scallop)
    {
        ScallopSeparator.Visibility = showScallop ? Visibility.Visible : Visibility.Collapsed;
        ScallopGroup.Visibility = showScallop ? Visibility.Visible : Visibility.Collapsed;
        if (showScallop)
        {
            ScallopBox.Text = InvariantNumber.Text(scallop);
        }
    }

    internal void ShowRectangle(bool showRectangle, bool rectangle)
    {
        RectangleSeparator.Visibility = showRectangle ? Visibility.Visible : Visibility.Collapsed;
        RectangleGroup.Visibility = showRectangle ? Visibility.Visible : Visibility.Collapsed;
        if (showRectangle)
        {
            RectangleToggle.IsChecked = rectangle;
        }
    }

    internal bool DisplaysStroke(Color color, double thickness)
    {
        return PropertyBarColor.Matches(ColorSwatch, ColorSwatchTransparentMark, color)
            && ThicknessBox.Text == InvariantNumber.Text(thickness);
    }

    internal bool DisplaysFill(Color fill, double opacity)
    {
        return PropertyBarColor.Matches(FillColorSwatch, FillColorSwatchTransparentMark, fill)
            && FillOpacityBox.Text == InvariantNumber.Text(opacity);
    }

    internal bool DisplaysScallop(bool showScallop, double scallop)
    {
        var scallopVisibility = showScallop ? Visibility.Visible : Visibility.Collapsed;
        if (ScallopSeparator.Visibility != scallopVisibility || ScallopGroup.Visibility != scallopVisibility)
        {
            return false;
        }

        return !showScallop || ScallopBox.Text == InvariantNumber.Text(scallop);
    }

    internal bool DisplaysRectangle(bool showRectangle, bool rectangle)
    {
        var rectangleVisibility = showRectangle ? Visibility.Visible : Visibility.Collapsed;
        if (RectangleSeparator.Visibility != rectangleVisibility || RectangleGroup.Visibility != rectangleVisibility)
        {
            return false;
        }

        return !showRectangle || RectangleToggle.IsChecked == rectangle;
    }

    internal void OpenColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(ColorSwatch, ColorSwatchTransparentMark, _rectCloudColorBorder, current, picked);
    }

    internal void OpenFillColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(FillColorSwatch, FillColorSwatchTransparentMark, _rectCloudFillColorBorder, current, picked);
    }

    private void ShowRectCloudColor(Color color)
    {
        PropertyBarColor.Show(ColorSwatch, ColorSwatchTransparentMark, _rectCloudColorBorder, color);
    }

    private void OnRectCloudColor(object sender, RoutedEventArgs e)
    {
        _rectCloudColorClicked?.Invoke();
    }

    private void OnRectCloudThickness(object sender, RoutedEventArgs e)
    {
        _rectCloudThicknessLostFocus?.Invoke();
    }

    private void OnRectCloudFillColor(object sender, RoutedEventArgs e)
    {
        _rectCloudFillColorClicked?.Invoke();
    }

    private void OnRectCloudFillOpacity(object sender, RoutedEventArgs e)
    {
        _rectCloudFillOpacityLostFocus?.Invoke();
    }

    private void OnRectCloudScallop(object sender, RoutedEventArgs e)
    {
        _rectCloudScallopLostFocus?.Invoke();
    }

    private void OnRectCloudInvert(object sender, RoutedEventArgs e)
    {
        _rectCloudInvertClicked?.Invoke();
    }

    private void OnRectCloudRectangle(object sender, RoutedEventArgs e)
    {
        _rectCloudRectangleClicked?.Invoke();
    }
}
