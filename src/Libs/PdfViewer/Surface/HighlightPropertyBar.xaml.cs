using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer.Surface;

public partial class HighlightPropertyBar : UserControl
{
    private readonly Brush _highlightColorBorder;
    private Action? _highlightColorClicked;
    private Action? _highlightOpacityLostFocus;

    public HighlightPropertyBar()
    {
        InitializeComponent();
        _highlightColorBorder = ColorSwatch.BorderBrush;
        PropertyNumericEnter.Attach(OpacityBox);
        PropertyTextSelect.Attach(OpacityBox);
    }

    internal string OpacityText => OpacityBox.Text;

    internal void Attach(Action colorClicked, Action opacityLostFocus)
    {
        ArgumentNullException.ThrowIfNull(colorClicked);
        ArgumentNullException.ThrowIfNull(opacityLostFocus);
        _highlightColorClicked = colorClicked;
        _highlightOpacityLostFocus = opacityLostFocus;
        ColorSwatch.Click += OnHighlightColor;
        OpacityBox.LostFocus += OnHighlightOpacity;
    }

    internal void Show(Color color, double opacity)
    {
        ShowHighlightColor(color);
        OpacityBox.Text = InvariantNumber.Text(opacity);
    }

    internal bool Displays(Color color, double opacity)
    {
        return PropertyBarColor.Matches(ColorSwatch, ColorSwatchTransparentMark, color)
            && OpacityBox.Text == InvariantNumber.Text(opacity);
    }

    internal void OpenColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(ColorSwatch, ColorSwatchTransparentMark, _highlightColorBorder, current, picked);
    }

    private void ShowHighlightColor(Color color)
    {
        PropertyBarColor.Show(ColorSwatch, ColorSwatchTransparentMark, _highlightColorBorder, color);
    }

    private void OnHighlightColor(object sender, RoutedEventArgs e)
    {
        _highlightColorClicked?.Invoke();
    }

    private void OnHighlightOpacity(object sender, RoutedEventArgs e)
    {
        _highlightOpacityLostFocus?.Invoke();
    }
}
