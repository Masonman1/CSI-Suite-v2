using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer;

internal static class OutlineHit
{
    public static PdfBookmark? BookmarkUnder(object? source)
    {
        var current = source as DependencyObject;
        while (current is not null)
        {
            if (current is TreeViewItem item && item.DataContext is PdfBookmark bookmark)
            {
                return bookmark;
            }

            current = current is Visual visual
                ? VisualTreeHelper.GetParent(visual)
                : LogicalTreeHelper.GetParent(current);
        }

        return null;
    }
}
