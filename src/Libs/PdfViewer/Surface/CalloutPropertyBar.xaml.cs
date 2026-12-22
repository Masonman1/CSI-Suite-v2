using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer.Surface;

public partial class CalloutPropertyBar : UserControl
{
    private readonly Brush _calloutTextColorBorder;
    private readonly Brush _calloutBorderColorBorder;
    private readonly Brush _calloutFillColorBorder;
    private Action? _calloutTextColorClicked;
    private Func<Task>? _calloutFontSizeLostFocus;
    private Func<Task>? _calloutBoldClicked;
    private Func<Task>? _calloutItalicClicked;
    private Func<Task>? _calloutUnderlineClicked;
    private Func<HorizontalAlignment?, Task>? _calloutAlignClicked;
    private Func<Task>? _calloutVerticalAlignmentChanged;
    private Action? _calloutBorderColorClicked;
    private Func<Task>? _calloutBorderThicknessLostFocus;
    private Action? _calloutFillColorClicked;
    private Func<Task>? _calloutFillOpacityLostFocus;

    public CalloutPropertyBar()
    {
        InitializeComponent();
        _calloutTextColorBorder = TextColorSwatch.BorderBrush;
        _calloutBorderColorBorder = BorderColorSwatch.BorderBrush;
        _calloutFillColorBorder = FillColorSwatch.BorderBrush;
        PropertyNumericEnter.Attach(FontSizeBox);
        PropertyTextSelect.Attach(FontSizeBox);
        PropertyNumericEnter.Attach(BorderThicknessBox);
        PropertyTextSelect.Attach(BorderThicknessBox);
        PropertyNumericEnter.Attach(FillOpacityBox);
        PropertyTextSelect.Attach(FillOpacityBox);
    }

    internal string FontSizeText => FontSizeBox.Text;

    internal string BorderThicknessText => BorderThicknessBox.Text;

    internal string FillOpacityText => FillOpacityBox.Text;

    internal void Attach(
        Action textColorClicked,
        Func<Task> fontSizeLostFocus,
        Func<Task> boldClicked,
        Func<Task> italicClicked,
        Func<Task> underlineClicked,
        Func<HorizontalAlignment?, Task> alignClicked,
        Func<Task> verticalAlignmentChanged,
        Action borderColorClicked,
        Func<Task> borderThicknessLostFocus,
        Action fillColorClicked,
        Func<Task> fillOpacityLostFocus)
    {
        ArgumentNullException.ThrowIfNull(textColorClicked);
        ArgumentNullException.ThrowIfNull(fontSizeLostFocus);
        ArgumentNullException.ThrowIfNull(boldClicked);
        ArgumentNullException.ThrowIfNull(italicClicked);
        ArgumentNullException.ThrowIfNull(underlineClicked);
        ArgumentNullException.ThrowIfNull(alignClicked);
        ArgumentNullException.ThrowIfNull(verticalAlignmentChanged);
        ArgumentNullException.ThrowIfNull(borderColorClicked);
        ArgumentNullException.ThrowIfNull(borderThicknessLostFocus);
        ArgumentNullException.ThrowIfNull(fillColorClicked);
        ArgumentNullException.ThrowIfNull(fillOpacityLostFocus);
        _calloutTextColorClicked = textColorClicked;
        _calloutFontSizeLostFocus = fontSizeLostFocus;
        _calloutBoldClicked = boldClicked;
        _calloutItalicClicked = italicClicked;
        _calloutUnderlineClicked = underlineClicked;
        _calloutAlignClicked = alignClicked;
        _calloutVerticalAlignmentChanged = verticalAlignmentChanged;
        _calloutBorderColorClicked = borderColorClicked;
        _calloutBorderThicknessLostFocus = borderThicknessLostFocus;
        _calloutFillColorClicked = fillColorClicked;
        _calloutFillOpacityLostFocus = fillOpacityLostFocus;
        TextColorSwatch.Click += OnCalloutTextColor;
        FontSizeBox.LostFocus += OnCalloutFontSize;
        BoldButton.Click += OnCalloutBold;
        ItalicButton.Click += OnCalloutItalic;
        UnderlineButton.Click += OnCalloutUnderline;
        AlignLeftButton.Click += OnCalloutAlign;
        AlignCenterButton.Click += OnCalloutAlign;
        AlignRightButton.Click += OnCalloutAlign;
        VerticalAlignmentBox.SelectionChanged += OnCalloutVerticalAlignment;
        BorderColorSwatch.Click += OnCalloutBorderColor;
        BorderThicknessBox.LostFocus += OnCalloutBorderThickness;
        FillColorSwatch.Click += OnCalloutFillColor;
        FillOpacityBox.LostFocus += OnCalloutFillOpacity;
    }

    internal void ShowTextColor(Color color)
    {
        PropertyBarColor.Show(TextColorSwatch, TextColorSwatchTransparentMark, _calloutTextColorBorder, color);
    }

    internal void ShowBorderColor(Color color)
    {
        PropertyBarColor.Show(BorderColorSwatch, BorderColorSwatchTransparentMark, _calloutBorderColorBorder, color);
    }

    internal void ShowFontSize(double fontSize)
    {
        FontSizeBox.Text = InvariantNumber.Text(fontSize);
    }

    internal void ShowVertical(VerticalAlignment vertical)
    {
        PropertyComboAlignment.Select(VerticalAlignmentBox, vertical.ToString());
    }

    internal void ShowFill(Color fill, double opacity)
    {
        PropertyBarColor.Show(FillColorSwatch, FillColorSwatchTransparentMark, _calloutFillColorBorder, fill);
        FillOpacityBox.Text = InvariantNumber.Text(opacity);
    }

    internal void ShowBorderThickness(double thickness)
    {
        BorderThicknessBox.Text = InvariantNumber.Text(thickness);
    }

    internal void OpenTextColor(Color current, Func<Color, Task> picked)
    {
        PropertyBarColor.Open(TextColorSwatch, TextColorSwatchTransparentMark, _calloutTextColorBorder, current, picked);
    }

    internal void OpenBorderColor(Color current, Func<Color, Task> picked)
    {
        PropertyBarColor.Open(BorderColorSwatch, BorderColorSwatchTransparentMark, _calloutBorderColorBorder, current, picked);
    }

    internal void OpenFillColor(Color current, Func<Color, Task> picked)
    {
        PropertyBarColor.Open(FillColorSwatch, FillColorSwatchTransparentMark, _calloutFillColorBorder, current, picked);
    }

    internal bool TryReadVertical(out VerticalAlignment vertical)
    {
        return PropertyComboAlignment.TryRead(VerticalAlignmentBox, out vertical);
    }

    private void OnCalloutTextColor(object sender, RoutedEventArgs e)
    {
        _calloutTextColorClicked?.Invoke();
    }

    private async void OnCalloutFontSize(object sender, RoutedEventArgs e)
    {
        if (_calloutFontSizeLostFocus is not null)
        {
            await _calloutFontSizeLostFocus();
        }
    }

    private async void OnCalloutBold(object sender, RoutedEventArgs e)
    {
        if (_calloutBoldClicked is not null)
        {
            await _calloutBoldClicked();
        }
    }

    private async void OnCalloutItalic(object sender, RoutedEventArgs e)
    {
        if (_calloutItalicClicked is not null)
        {
            await _calloutItalicClicked();
        }
    }

    private async void OnCalloutUnderline(object sender, RoutedEventArgs e)
    {
        if (_calloutUnderlineClicked is not null)
        {
            await _calloutUnderlineClicked();
        }
    }

    private async void OnCalloutAlign(object sender, RoutedEventArgs e)
    {
        if (_calloutAlignClicked is not null)
        {
            await _calloutAlignClicked(PropertyBarAlign.Read(sender, AlignLeftButton, AlignCenterButton, AlignRightButton));
        }
    }

    private async void OnCalloutVerticalAlignment(object sender, SelectionChangedEventArgs e)
    {
        if (e.RemovedItems.Count == 0)
        {
            return;
        }

        if (_calloutVerticalAlignmentChanged is not null)
        {
            await _calloutVerticalAlignmentChanged();
        }
    }

    private void OnCalloutBorderColor(object sender, RoutedEventArgs e)
    {
        _calloutBorderColorClicked?.Invoke();
    }

    private async void OnCalloutBorderThickness(object sender, RoutedEventArgs e)
    {
        if (_calloutBorderThicknessLostFocus is not null)
        {
            await _calloutBorderThicknessLostFocus();
        }
    }

    private void OnCalloutFillColor(object sender, RoutedEventArgs e)
    {
        _calloutFillColorClicked?.Invoke();
    }

    private async void OnCalloutFillOpacity(object sender, RoutedEventArgs e)
    {
        if (_calloutFillOpacityLostFocus is not null)
        {
            await _calloutFillOpacityLostFocus();
        }
    }
}
