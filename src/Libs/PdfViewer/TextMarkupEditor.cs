using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TextMarkupEditor
{
    private readonly Action<string> _commit;
    private TextBox? _box;
    private bool _textBox;
    private Point _start;
    private Point _end;

    public TextMarkupEditor(Action<string> commit)
    {
        _commit = commit;
    }

    public bool IsOpen => _box is not null;

    public void Open(Panel host, TextMarkup placement, string text, bool select, double fontSize, Color color, TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(placement);
        ArgumentNullException.ThrowIfNull(text);
        Close();
        _textBox = placement.Kind == TextMarkupKind.TextBox;
        _start = placement.Start;
        _end = placement.End;
        var box = new TextBox
        {
            Text = text,
            AcceptsReturn = false,
            Background = Brushes.Transparent,
            BorderThickness = _textBox ? new Thickness(OverlayResources.Get<double>(OverlayResources.PenWidthKey)) : new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            TextWrapping = _textBox ? TextWrapping.Wrap : TextWrapping.NoWrap
        };
        box.LostKeyboardFocus += OnLostFocus;
        _box = box;
        host.Children.Add(box);
        Apply(fontSize, color, style);
        box.Focus();
        if (select)
        {
            box.SelectAll();
        }
    }

    public void Apply(double fontSize, Color color, TextStyle style)
    {
        if (_box is null)
        {
            return;
        }

        var brush = new SolidColorBrush(color);
        brush.Freeze();
        _box.FontFamily = new FontFamily(style.FontFamily);
        _box.FontWeight = style.Bold ? FontWeights.Bold : FontWeights.Normal;
        _box.FontStyle = style.Italic ? FontStyles.Italic : FontStyles.Normal;
        _box.TextDecorations = style.Underline ? TextDecorations.Underline : null;
        _box.TextAlignment = style.Alignment;
        _box.FontSize = fontSize;
        _box.Foreground = brush;
        _box.CaretBrush = brush;
        _box.BorderBrush = brush;
        _box.Margin = new Thickness(_start.X, _start.Y, 0, 0);
        if (_textBox)
        {
            _box.Width = Math.Max(0, _end.X - _start.X);
            _box.Height = Math.Max(0, _end.Y - _start.Y);
            return;
        }

        _box.MinWidth = fontSize;
        _box.ClearValue(FrameworkElement.WidthProperty);
        _box.ClearValue(FrameworkElement.HeightProperty);
    }

    public void Commit()
    {
        if (_box is null)
        {
            return;
        }

        var text = _box.Text;
        Close();
        _commit(text);
    }

    public void Close()
    {
        if (_box is null)
        {
            return;
        }

        var box = _box;
        _box = null;
        box.LostKeyboardFocus -= OnLostFocus;
        if (box.Parent is Panel panel)
        {
            panel.Children.Remove(box);
            panel.UpdateLayout();
        }

        // The editor was the mouse target. Resync so the next press is delivered.
        if (Mouse.PrimaryDevice.ActiveSource != null)
        {
            Mouse.PrimaryDevice.Synchronize();
        }
    }

    public bool ContainsSource(object? source)
    {
        return _box is not null
            && source is DependencyObject node
            && (ReferenceEquals(node, _box) || _box.IsAncestorOf(node));
    }

    private void OnLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        Commit();
    }
}
