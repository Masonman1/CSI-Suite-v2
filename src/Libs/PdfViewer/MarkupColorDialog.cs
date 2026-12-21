using System.Windows.Forms;
using System.Windows.Media;

namespace PdfViewer;

internal static class MarkupColorDialog
{
    public static ColorDialog Create(Color current)
    {
        return new ColorDialog
        {
            Color = System.Drawing.Color.FromArgb(current.R, current.G, current.B),
            FullOpen = true,
            AnyColor = true,
            SolidColorOnly = true,
        };
    }

    public static Color Read(ColorDialog dialog)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        return Color.FromRgb(dialog.Color.R, dialog.Color.G, dialog.Color.B);
    }

    public static bool TryPick(Color current, out Color chosen)
    {
        using var choice = new MarkupColorChoice(current);
        if (choice.ShowDialog() != DialogResult.OK)
        {
            chosen = default;
            return false;
        }

        chosen = choice.Chosen;
        return true;
    }
}
