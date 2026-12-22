using System.Windows;
using System.Windows.Controls;

namespace PdfViewer.Surface;

internal static class PaneSplitterLayout
{
    internal static void Apply(
        ColumnDefinition paneColumn,
        GridSplitter splitter,
        double width,
        double minWidth,
        bool open)
    {
        ArgumentNullException.ThrowIfNull(paneColumn);
        ArgumentNullException.ThrowIfNull(splitter);
        if (!double.IsFinite(width) || width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (!double.IsFinite(minWidth) || minWidth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minWidth));
        }

        if (open)
        {
            paneColumn.MinWidth = minWidth;
            paneColumn.Width = new GridLength(width);
            splitter.Visibility = Visibility.Visible;
            return;
        }

        paneColumn.MinWidth = 0;
        paneColumn.Width = GridLength.Auto;
        splitter.Visibility = Visibility.Collapsed;
    }

    internal static double ReadWidth(ColumnDefinition paneColumn, double fallback)
    {
        ArgumentNullException.ThrowIfNull(paneColumn);
        if (paneColumn.Width.IsAbsolute && paneColumn.Width.Value > 0)
        {
            return paneColumn.Width.Value;
        }

        if (paneColumn.ActualWidth > 0)
        {
            return paneColumn.ActualWidth;
        }

        return fallback;
    }
}
