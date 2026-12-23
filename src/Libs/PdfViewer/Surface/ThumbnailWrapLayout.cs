using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer.Surface;

internal static class ThumbnailWrapLayout
{
    internal static WrapPanel? Find(DependencyObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root is WrapPanel wrap)
        {
            return wrap;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = Find(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    internal static ThumbnailLayout Read(ListBox list, WrapPanel wrap)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(wrap);
        var count = list.Items.Count;
        var gap = (double)list.FindResource("App.ThumbGap");
        if (count <= 0 || list.ItemContainerGenerator.ContainerFromIndex(0) is not ListBoxItem first)
        {
            return new ThumbnailLayout(1, count, 0, 0, gap, 0, 0, 0);
        }

        var origin = first.TransformToAncestor(wrap).Transform(new Point(0, 0));
        var slotWidth = first.ActualWidth;
        var slotHeight = first.ActualHeight;
        var columns = 1;
        for (var index = 1; index < count; index++)
        {
            if (list.ItemContainerGenerator.ContainerFromIndex(index) is not ListBoxItem item)
            {
                break;
            }

            var point = item.TransformToAncestor(wrap).Transform(new Point(0, 0));
            if (Math.Abs(point.Y - origin.Y) >= 1)
            {
                break;
            }

            columns++;
        }

        return new ThumbnailLayout(columns, count, slotWidth, slotHeight, gap, origin.X, 0, 0);
    }
}
