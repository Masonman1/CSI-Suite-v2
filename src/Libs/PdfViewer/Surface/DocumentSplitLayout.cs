using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer.Surface;

internal static class DocumentSplitLayout
{
    internal static void Show(
        Grid grid,
        FrameworkElement primary,
        FrameworkElement second,
        bool vertical,
        double ratio,
        double splitterSize,
        Brush splitterBrush)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentNullException.ThrowIfNull(splitterBrush);
        if (!SplitterPositions.IsRatio(ratio))
        {
            throw new ArgumentOutOfRangeException(nameof(ratio));
        }

        if (!double.IsFinite(splitterSize) || splitterSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(splitterSize));
        }

        var splitter = Find(grid) ?? Create(grid, splitterSize, splitterBrush);
        grid.RowDefinitions.Clear();
        grid.ColumnDefinitions.Clear();
        var first = new GridLength(ratio, GridUnitType.Star);
        var rest = new GridLength(1 - ratio, GridUnitType.Star);
        if (vertical)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = first });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = rest });
            Place(primary, 0, 0);
            Place(splitter, 1, 0);
            Place(second, 2, 0);
            splitter.ResizeDirection = GridResizeDirection.Columns;
            splitter.Width = splitterSize;
            splitter.ClearValue(FrameworkElement.HeightProperty);
            splitter.HorizontalAlignment = HorizontalAlignment.Center;
            splitter.VerticalAlignment = VerticalAlignment.Stretch;
            return;
        }

        grid.RowDefinitions.Add(new RowDefinition { Height = first });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = rest });
        Place(primary, 0, 0);
        Place(splitter, 0, 1);
        Place(second, 0, 2);
        splitter.ResizeDirection = GridResizeDirection.Rows;
        splitter.Height = splitterSize;
        splitter.ClearValue(FrameworkElement.WidthProperty);
        splitter.HorizontalAlignment = HorizontalAlignment.Stretch;
        splitter.VerticalAlignment = VerticalAlignment.Center;
    }

    internal static void Hide(Grid grid, FrameworkElement primary)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(primary);
        if (Find(grid) is GridSplitter splitter)
        {
            grid.Children.Remove(splitter);
        }

        grid.RowDefinitions.Clear();
        grid.ColumnDefinitions.Clear();
        Grid.SetRow(primary, 0);
        Grid.SetColumn(primary, 0);
    }

    internal static GridSplitter? Find(Grid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        foreach (UIElement child in grid.Children)
        {
            if (child is GridSplitter splitter)
            {
                return splitter;
            }
        }

        return null;
    }

    internal static double ReadRatio(
        Grid grid,
        FrameworkElement primary,
        FrameworkElement second,
        bool vertical,
        double fallback)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(second);
        double first;
        double rest;
        if (vertical && grid.ColumnDefinitions.Count == 3)
        {
            first = Length(grid.ColumnDefinitions[0].Width, primary.ActualWidth);
            rest = Length(grid.ColumnDefinitions[2].Width, second.ActualWidth);
        }
        else if (!vertical && grid.RowDefinitions.Count == 3)
        {
            first = Length(grid.RowDefinitions[0].Height, primary.ActualHeight);
            rest = Length(grid.RowDefinitions[2].Height, second.ActualHeight);
        }
        else
        {
            first = vertical ? primary.ActualWidth : primary.ActualHeight;
            rest = vertical ? second.ActualWidth : second.ActualHeight;
        }

        var total = first + rest;
        if (total <= 0)
        {
            return fallback;
        }

        var ratio = first / total;
        return SplitterPositions.IsRatio(ratio) ? ratio : fallback;
    }

    private static double Length(GridLength length, double actual)
    {
        if (length.IsStar && length.Value > 0)
        {
            return length.Value;
        }

        if (length.IsAbsolute && length.Value > 0)
        {
            return length.Value;
        }

        return actual;
    }

    private static GridSplitter Create(Grid grid, double splitterSize, Brush splitterBrush)
    {
        var splitter = new GridSplitter
        {
            Background = splitterBrush,
            Width = splitterSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Stretch,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
            ResizeDirection = GridResizeDirection.Columns
        };
        grid.Children.Add(splitter);
        return splitter;
    }

    private static void Place(FrameworkElement element, int column, int row)
    {
        Grid.SetColumn(element, column);
        Grid.SetRow(element, row);
    }
}
