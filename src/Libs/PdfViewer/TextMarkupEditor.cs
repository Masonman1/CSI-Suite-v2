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

    public void Open(Panel host, TextMarkup placement, string text, bool select, double zoom, double fontSize, Color color)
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
        Apply(zoom, fontSize, color);
        box.Focus();
        if (select)
        {
            box.SelectAll();
        }
    }

    public void Apply(double zoom, double fontSize, Color color)
    {
        if (_box is null)
        {
            return;
        }

        var brush = new SolidColorBrush(color);
        brush.Freeze();
        _box.FontFamily = new FontFamily(OverlayResources.Get<string>(OverlayResources.FontFamilyKey));
        _box.FontSize = fontSize * zoom;
        _box.Foreground = brush;
        _box.CaretBrush = brush;
        _box.BorderBrush = brush;
        _box.Margin = new Thickness(_start.X * zoom, _start.Y * zoom, 0, 0);
        if (_textBox)
        {
            _box.Width = Math.Max(0, (_end.X - _start.X) * zoom);
            _box.Height = Math.Max(0, (_end.Y - _start.Y) * zoom);
            return;
        }

        _box.MinWidth = fontSize * zoom;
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
