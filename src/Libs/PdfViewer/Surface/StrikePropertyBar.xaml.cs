using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer.Surface;

public partial class StrikePropertyBar : UserControl
{
    private readonly Brush _strikeColorBorder;
    private Action? _strikeColorClicked;
    private Action? _strikeThicknessLostFocus;

    public StrikePropertyBar()
    {
        InitializeComponent();
        _strikeColorBorder = ColorSwatch.BorderBrush;
        PropertyNumericEnter.Attach(ThicknessBox);
        PropertyTextSelect.Attach(ThicknessBox);
    }

    internal string ThicknessText => ThicknessBox.Text;

    internal void Attach(Action colorClicked, Action thicknessLostFocus)
    {
        ArgumentNullException.ThrowIfNull(colorClicked);
        ArgumentNullException.ThrowIfNull(thicknessLostFocus);
        _strikeColorClicked = colorClicked;
        _strikeThicknessLostFocus = thicknessLostFocus;
        ColorSwatch.Click += OnStrikeColor;
        ThicknessBox.LostFocus += OnStrikeThickness;
    }

    internal void Show(Color color, double thickness)
    {
        ShowStrikeColor(color);
        ThicknessBox.Text = InvariantNumber.Text(thickness);
    }

    internal bool Displays(Color color, double thickness)
    {
        return PropertyBarColor.Matches(ColorSwatch, ColorSwatchTransparentMark, color)
            && ThicknessBox.Text == InvariantNumber.Text(thickness);
    }

    internal void OpenColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(ColorSwatch, ColorSwatchTransparentMark, _strikeColorBorder, current, picked);
    }

    private void ShowStrikeColor(Color color)
    {
        PropertyBarColor.Show(ColorSwatch, ColorSwatchTransparentMark, _strikeColorBorder, color);
    }

    private void OnStrikeColor(object sender, RoutedEventArgs e)
    {
        _strikeColorClicked?.Invoke();
    }

    private void OnStrikeThickness(object sender, RoutedEventArgs e)
    {
        _strikeThicknessLostFocus?.Invoke();
    }
}
