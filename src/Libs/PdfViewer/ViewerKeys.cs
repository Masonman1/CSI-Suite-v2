using System.Windows.Input;

namespace PdfViewer;

internal static class ViewerKeys
{
    public static void Route(
        KeyEventArgs e,
        bool textOpen,
        bool markupActive,
        bool cropActive,
        bool renameOpen,
        bool outlineFocused,
        PdfBookmark? selected,
        Action commitText,
        Action closeText,
        Action cancelMarkup,
        Action confirmCrop,
        Action cancelCrop,
        Action commitRename,
        Action closeRename,
        Action<PdfBookmark> renameBookmark,
        Action<PdfBookmark> deleteBookmark,
        Action clearSelection,
        Action deleteSelection)
    {
        ArgumentNullException.ThrowIfNull(e);
        ArgumentNullException.ThrowIfNull(commitText);
        ArgumentNullException.ThrowIfNull(closeText);
        ArgumentNullException.ThrowIfNull(cancelMarkup);
        ArgumentNullException.ThrowIfNull(confirmCrop);
        ArgumentNullException.ThrowIfNull(cancelCrop);
        ArgumentNullException.ThrowIfNull(commitRename);
        ArgumentNullException.ThrowIfNull(closeRename);
        ArgumentNullException.ThrowIfNull(renameBookmark);
        ArgumentNullException.ThrowIfNull(deleteBookmark);
        ArgumentNullException.ThrowIfNull(clearSelection);
        ArgumentNullException.ThrowIfNull(deleteSelection);
        if (textOpen)
        {
            if (e.Key == Key.Enter)
            {
                commitText();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                closeText();
                e.Handled = true;
            }

            return;
        }

        if (markupActive)
        {
            if (e.Key == Key.Escape)
            {
                cancelMarkup();
            }
            else if (e.Key == Key.Delete)
            {
                deleteSelection();
            }

            e.Handled = true;
            return;
        }

        if (cropActive)
        {
            if (e.Key == Key.Enter)
            {
                confirmCrop();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                cancelCrop();
                e.Handled = true;
            }

            return;
        }

        if (renameOpen)
        {
            if (e.Key == Key.Enter)
            {
                commitRename();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                closeRename();
                e.Handled = true;
            }

            return;
        }

        if (e.Key == Key.Delete && !outlineFocused)
        {
            deleteSelection();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            clearSelection();
            e.Handled = true;
            return;
        }

        if (!outlineFocused)
        {
            return;
        }

        if (e.Key == Key.F2 && selected is not null)
        {
            renameBookmark(selected);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete && selected is not null)
        {
            deleteBookmark(selected);
            e.Handled = true;
        }
    }
}
