using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer.Surface;

public partial class ShapePropertyBar : UserControl
{
    private readonly Brush _shapeColorBorder;
    private Action? _shapeColorClicked;
    private Action? _shapeThicknessLostFocus;
    private Action? _shapeArrowSizeLostFocus;

    public ShapePropertyBar()
    {
        InitializeComponent();
        _shapeColorBorder = ColorSwatch.BorderBrush;
        PropertyNumericEnter.Attach(ThicknessBox);
        PropertyTextSelect.Attach(ThicknessBox);
        PropertyNumericEnter.Attach(ArrowSizeBox);
        PropertyTextSelect.Attach(ArrowSizeBox);
    }

    internal string ThicknessText => ThicknessBox.Text;

    internal string ArrowSizeText => ArrowSizeBox.Text;

    internal void Attach(Action colorClicked, Action thicknessLostFocus, Action arrowSizeLostFocus)
    {
        ArgumentNullException.ThrowIfNull(colorClicked);
        ArgumentNullException.ThrowIfNull(thicknessLostFocus);
        ArgumentNullException.ThrowIfNull(arrowSizeLostFocus);
        _shapeColorClicked = colorClicked;
        _shapeThicknessLostFocus = thicknessLostFocus;
        _shapeArrowSizeLostFocus = arrowSizeLostFocus;
        ColorSwatch.Click += OnShapeColor;
        ThicknessBox.LostFocus += OnShapeThickness;
        ArrowSizeBox.LostFocus += OnShapeArrowSize;
    }

    internal void Show(Color color, double thickness, bool showArrowSize, double arrowSize)
    {
        ShowShapeColor(color);
        ThicknessBox.Text = InvariantNumber.Text(thickness);
        ArrowSizeSeparator.Visibility = showArrowSize ? Visibility.Visible : Visibility.Collapsed;
        ArrowSizeGroup.Visibility = showArrowSize ? Visibility.Visible : Visibility.Collapsed;
        if (showArrowSize)
        {
            ArrowSizeBox.Text = InvariantNumber.Text(arrowSize);
        }
    }

    internal bool Displays(Color color, double thickness, bool showArrowSize, double arrowSize)
    {
        if (!PropertyBarColor.Matches(ColorSwatch, ColorSwatchTransparentMark, color)
            || ThicknessBox.Text != InvariantNumber.Text(thickness))
        {
            return false;
        }

        var arrow = showArrowSize ? Visibility.Visible : Visibility.Collapsed;
        if (ArrowSizeSeparator.Visibility != arrow || ArrowSizeGroup.Visibility != arrow)
        {
            return false;
        }

        return !showArrowSize || ArrowSizeBox.Text == InvariantNumber.Text(arrowSize);
    }

    internal void OpenColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(ColorSwatch, ColorSwatchTransparentMark, _shapeColorBorder, current, picked);
    }

    private void ShowShapeColor(Color color)
    {
        PropertyBarColor.Show(ColorSwatch, ColorSwatchTransparentMark, _shapeColorBorder, color);
    }

    private void OnShapeColor(object sender, RoutedEventArgs e)
    {
        _shapeColorClicked?.Invoke();
    }

    private void OnShapeThickness(object sender, RoutedEventArgs e)
    {
        _shapeThicknessLostFocus?.Invoke();
    }

    private void OnShapeArrowSize(object sender, RoutedEventArgs e)
    {
        _shapeArrowSizeLostFocus?.Invoke();
    }
}
