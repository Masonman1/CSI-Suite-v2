using System.Windows.Controls;
using System.Windows.Input;

namespace PdfViewer;

internal static class PropertyTextSelect
{
    internal static void Attach(TextBox box)
    {
        ArgumentNullException.ThrowIfNull(box);
        box.GotKeyboardFocus += OnFocus;
        box.PreviewMouseLeftButtonDown += OnClick;
    }

    private static void OnFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox box)
        {
            box.SelectAll();
        }
    }

    private static void OnClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not TextBox box)
        {
            return;
        }

        if (!box.IsKeyboardFocusWithin)
        {
            box.Focus();
        }

        box.SelectAll();
        e.Handled = true;
    }
}
