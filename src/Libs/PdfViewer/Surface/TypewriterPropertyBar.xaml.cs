using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer.Surface;

public partial class TypewriterPropertyBar : UserControl
{
    private readonly Brush _solidBorder;
    private Action? _colorClicked;
    private Func<Task>? _fontSizeLostFocus;
    private Func<Task>? _boldClicked;
    private Func<Task>? _italicClicked;
    private Func<Task>? _underlineClicked;
    private Func<HorizontalAlignment?, Task>? _alignClicked;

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
        Func<Task> fontSizeLostFocus,
        Func<Task> boldClicked,
        Func<Task> italicClicked,
        Func<Task> underlineClicked,
        Func<HorizontalAlignment?, Task> alignClicked)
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

    internal void OpenColor(Color current, Action<Color> picked)
    {
        ArgumentNullException.ThrowIfNull(picked);
        MarkupColorPalette.Open(ColorSwatch, current, chosen =>
        {
            ShowColor(chosen);
            picked(chosen);
        });
    }

    private void ShowColor(Color color)
    {
        PropertyBarColor.Show(ColorSwatch, ColorSwatchTransparentMark, _solidBorder, color);
    }

    private void OnColor(object sender, RoutedEventArgs e)
    {
        _colorClicked?.Invoke();
    }

    private async void OnFontSize(object sender, RoutedEventArgs e)
    {
        if (_fontSizeLostFocus is not null)
        {
            await _fontSizeLostFocus();
        }
    }

    private async void OnBold(object sender, RoutedEventArgs e)
    {
        if (_boldClicked is not null)
        {
            await _boldClicked();
        }
    }

    private async void OnItalic(object sender, RoutedEventArgs e)
    {
        if (_italicClicked is not null)
        {
            await _italicClicked();
        }
    }

    private async void OnUnderline(object sender, RoutedEventArgs e)
    {
        if (_underlineClicked is not null)
        {
            await _underlineClicked();
        }
    }

    private async void OnAlign(object sender, RoutedEventArgs e)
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

        if (_alignClicked is not null)
        {
            await _alignClicked(horizontal);
        }
    }
}
