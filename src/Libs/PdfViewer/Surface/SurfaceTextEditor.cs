using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class SurfaceTextEditor
{
    private readonly Action<string> _commit;
    private readonly Action _cancel;
    private readonly Action? _escape;
    private readonly bool _typewriter;
    private readonly bool _textBox;
    private double _fontSize;
    private TextBox? _box;
    private double _minWidth;
    private double _minHeight;

    public SurfaceTextEditor(
        Panel host,
        TextPlacement placement,
        Action<string> commit,
        Action cancel,
        bool typewriter = false,
        Action? escape = null,
        bool textBox = false)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(placement.Text);
        ArgumentNullException.ThrowIfNull(commit);
        ArgumentNullException.ThrowIfNull(cancel);
        _commit = commit;
        _cancel = cancel;
        _escape = escape;
        _typewriter = typewriter;
        _textBox = textBox;
        var box = new TextBox
        {
            Text = placement.Text,
            AcceptsReturn = typewriter || textBox,
            Background = textBox ? Brushes.Transparent : Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalContentAlignment = HorizontalAlignment.Left
        };
        box.PreviewKeyDown += OnPreviewKeyDown;
        box.LostKeyboardFocus += OnLostFocus;
        box.TextChanged += OnTextChanged;
        _box = box;
        host.Children.Add(box);
        Apply(placement);
        Move(placement.Bounds, 1);
    }

    internal bool IsOpen => _box is not null;

    internal string Draft
    {
        get => _box?.Text ?? string.Empty;
        set
        {
            if (_box is not null)
            {
                _box.Text = value;
            }
        }
    }

    internal int Caret
    {
        get => _box?.SelectionStart ?? 0;
        set
        {
            if (_box is null)
            {
                return;
            }

            _box.SelectionStart = value;
            _box.SelectionLength = 0;
        }
    }

    internal bool Focus()
    {
        return _box?.Focus() ?? false;
    }

    internal void Apply(TextPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(placement.Text);
        if (_box is not TextBox box)
        {
            return;
        }

        _fontSize = placement.FontSize;
        var brush = new SolidColorBrush(placement.Color);
        brush.Freeze();
        box.FontFamily = new FontFamily(placement.FontFamily);
        box.FontWeight = placement.Bold ? FontWeights.Bold : FontWeights.Normal;
        box.FontStyle = placement.Italic ? FontStyles.Italic : FontStyles.Normal;
        box.Foreground = brush;
        box.CaretBrush = brush;
        box.VerticalContentAlignment = placement.VerticalAlignment;
        box.TextAlignment = placement.HorizontalAlignment switch
        {
            HorizontalAlignment.Center => TextAlignment.Center,
            HorizontalAlignment.Right => TextAlignment.Right,
            _ => TextAlignment.Left
        };
        box.TextDecorations = placement.Underline ? TextDecorations.Underline : null;
    }

    internal void Move(Rect viewBounds, double zoom)
    {
        if (_box is null)
        {
            return;
        }

        var scale = zoom > 0 && double.IsFinite(zoom) ? zoom : 1;
        Canvas.SetLeft(_box, viewBounds.X);
        Canvas.SetTop(_box, viewBounds.Y);
        _minWidth = Math.Max(0, viewBounds.Width);
        _minHeight = Math.Max(0, viewBounds.Height);
        _box.Width = _minWidth;
        _box.Height = _minHeight;
        _box.FontSize = _fontSize * scale;
        Fit();
    }

    internal void HandleKey(Key key, ModifierKeys modifiers)
    {
        if (_box is null)
        {
            return;
        }

        if (key == Key.Escape)
        {
            if (_typewriter || _textBox)
            {
                Commit();
                _escape?.Invoke();
                return;
            }

            Cancel();
            return;
        }

        if (key != Key.Enter)
        {
            return;
        }

        if (_typewriter || _textBox || (modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
        {
            InsertNewline();
            return;
        }

        Commit();
    }

    internal void Commit()
    {
        if (_box is not TextBox box)
        {
            return;
        }

        Close();
        _commit(box.Text);
    }

    internal void Cancel()
    {
        if (_box is null)
        {
            return;
        }

        Close();
        _cancel();
    }

    internal void Close()
    {
        if (_box is null)
        {
            return;
        }

        var box = _box;
        _box = null;
        box.PreviewKeyDown -= OnPreviewKeyDown;
        box.LostKeyboardFocus -= OnLostFocus;
        box.TextChanged -= OnTextChanged;
        if (box.Parent is Panel panel)
        {
            panel.Children.Remove(box);
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter && e.Key != Key.Escape)
        {
            return;
        }

        e.Handled = true;
        HandleKey(e.Key, Keyboard.Modifiers);
    }

    private void OnLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_typewriter || _textBox)
        {
            return;
        }

        Commit();
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        Fit();
    }

    private void Fit()
    {
        if (!_typewriter || _box is not TextBox box)
        {
            return;
        }

        box.MinWidth = _minWidth;
        box.MinHeight = _minHeight;
        box.Width = double.NaN;
        box.Height = double.NaN;
        box.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        box.Width = Math.Max(_minWidth, box.DesiredSize.Width);
        box.Height = Math.Max(_minHeight, box.DesiredSize.Height);
    }

    private void InsertNewline()
    {
        if (_box is null)
        {
            return;
        }

        var box = _box;
        var index = box.SelectionStart;
        var text = box.Text.Remove(index, box.SelectionLength);
        const string newline = "\n";
        box.Text = text.Insert(index, newline);
        box.SelectionStart = index + newline.Length;
        box.SelectionLength = 0;
    }
}
