using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PdfViewer;

internal static class PropertyNumericEnter
{
    internal static void Attach(TextBox box)
    {
        ArgumentNullException.ThrowIfNull(box);
        box.PreviewKeyDown += OnEnter;
    }

    private static void OnEnter(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox box)
        {
            return;
        }

        e.Handled = true;
        if (!box.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)))
        {
            box.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
        }
    }
}
