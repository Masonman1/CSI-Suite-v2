using System.Windows.Controls;

namespace PdfViewer;

internal static class PropertyComboAlignment
{
    internal static void Select(ComboBox box, string value)
    {
        foreach (var item in box.Items)
        {
            if (item is ComboBoxItem choice && Equals(choice.Content, value))
            {
                box.SelectedItem = choice;
                return;
            }
        }
    }

    internal static bool TryRead<T>(ComboBox box, out T alignment)
        where T : struct
    {
        alignment = default;
        if (box.SelectedItem is not ComboBoxItem choice || choice.Content is not string text)
        {
            return false;
        }

        return Enum.TryParse(text, ignoreCase: true, out alignment);
    }
}
