using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer.Surface;

public partial class TypewriterPropertyBar : UserControl
{
    private readonly Brush _solidBorder;
    private Action? _colorClicked;
    private Action? _fontSizeLostFocus;
    private Action? _boldClicked;
    private Action? _italicClicked;
    private Action? _underlineClicked;
    private Action<HorizontalAlignment?>? _alignClicked;

    public TypewriterPropertyBar()
    {
        InitializeComponent();
        _solidBorder = ColorSwatch.BorderBrush;
        PropertyNumericEnter.Attach(FontSizeBox);
        PropertyTextSelect.Attach(FontSizeBox);
    }

    internal string FontSizeText => FontSizeBox.Text;

    internal void Attach(
        Action colorClicked,
        Action fontSizeLostFocus,
        Action boldClicked,
        Action italicClicked,
        Action underlineClicked,
        Action<HorizontalAlignment?> alignClicked)
    {
        ArgumentNullException.ThrowIfNull(colorClicked);
        ArgumentNullException.ThrowIfNull(fontSizeLostFocus);
        ArgumentNullException.ThrowIfNull(boldClicked);
        ArgumentNullException.ThrowIfNull(italicClicked);
        ArgumentNullException.ThrowIfNull(underlineClicked);
        ArgumentNullException.ThrowIfNull(alignClicked);
        _colorClicked = colorClicked;
        _fontSizeLostFocus = fontSizeLostFocus;
        _boldClicked = boldClicked;
        _italicClicked = italicClicked;
        _underlineClicked = underlineClicked;
        _alignClicked = alignClicked;
        ColorSwatch.Click += OnColor;
        FontSizeBox.LostFocus += OnFontSize;
        BoldButton.Click += OnBold;
        ItalicButton.Click += OnItalic;
        UnderlineButton.Click += OnUnderline;
        AlignLeftButton.Click += OnAlign;
        AlignCenterButton.Click += OnAlign;
        AlignRightButton.Click += OnAlign;
    }

    internal void Show(double fontSize, Color color)
    {
        ShowColor(color);
        FontSizeBox.Text = InvariantNumber.Text(fontSize);
    }

    internal bool Displays(double fontSize, Color color)
    {
        return PropertyBarColor.Matches(ColorSwatch, ColorSwatchTransparentMark, color)
            && FontSizeBox.Text == InvariantNumber.Text(fontSize);
    }

    internal void OpenColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(ColorSwatch, ColorSwatchTransparentMark, _solidBorder, current, picked);
    }

    private void ShowColor(Color color)
    {
        PropertyBarColor.Show(ColorSwatch, ColorSwatchTransparentMark, _solidBorder, color);
    }

    private void OnColor(object sender, RoutedEventArgs e)
    {
        _colorClicked?.Invoke();
    }

    private void OnFontSize(object sender, RoutedEventArgs e)
    {
        _fontSizeLostFocus?.Invoke();
    }

    private void OnBold(object sender, RoutedEventArgs e)
    {
        _boldClicked?.Invoke();
    }

    private void OnItalic(object sender, RoutedEventArgs e)
    {
        _italicClicked?.Invoke();
    }

    private void OnUnderline(object sender, RoutedEventArgs e)
    {
        _underlineClicked?.Invoke();
    }

    private void OnAlign(object sender, RoutedEventArgs e)
    {
        if (sender is not Button clicked)
        {
            return;
        }

        HorizontalAlignment? horizontal = null;
        if (ReferenceEquals(clicked, AlignLeftButton))
        {
            horizontal = HorizontalAlignment.Left;
        }
        else if (ReferenceEquals(clicked, AlignCenterButton))
        {
            horizontal = HorizontalAlignment.Center;
        }
        else if (ReferenceEquals(clicked, AlignRightButton))
        {
            horizontal = HorizontalAlignment.Right;
        }

        _alignClicked?.Invoke(horizontal);
    }
}
