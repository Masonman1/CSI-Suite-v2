using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace PdfViewer;

internal static class PropertyBarColor
{
    internal static void Show(Button button, Line mark, Brush solidBorder, Color color)
    {
        if (color.A == 0)
        {
            button.Background = Brushes.Transparent;
            button.BorderBrush = Brushes.Black;
            mark.Visibility = Visibility.Visible;
            return;
        }

        button.Background = new SolidColorBrush(color);
        button.BorderBrush = solidBorder;
        mark.Visibility = Visibility.Collapsed;
    }

    internal static bool Matches(Button button, Line mark, Color color)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(mark);
        if (color.A == 0)
        {
            return button.Background == Brushes.Transparent && mark.Visibility == Visibility.Visible;
        }

        return mark.Visibility == Visibility.Collapsed
            && button.Background is SolidColorBrush brush
            && brush.Color == color;
    }

    internal static void Open(Button button, Line mark, Brush solidBorder, Color current, Action<Color> picked)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(mark);
        ArgumentNullException.ThrowIfNull(solidBorder);
        ArgumentNullException.ThrowIfNull(picked);
        MarkupColorPalette.Open(button, current, chosen =>
        {
            Show(button, mark, solidBorder, chosen);
            picked(chosen);
        });
    }
}
