using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class ThumbnailReflowHostTests
{
    [Fact]
    public void Pages_panel_reflows_placeholders_by_available_width()
    {
        RunReflow(waitForSnapshots: false);
    }

    [Fact]
    public void Pages_panel_reflows_snapshots_by_available_width()
    {
        RunReflow(waitForSnapshots: true);
    }

    private static void RunReflow(bool waitForSnapshots)
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var pageCount = waitForSnapshots ? 40 : 300;
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= pageCount; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 20000);
                    opening.GetAwaiter().GetResult();
                    var list = Assert.IsType<ListBox>(window.FindName("PageList"));
                    var pane = Assert.IsType<ColumnDefinition>(window.FindName("PaneColumn"));
                    var thumbWidth = Assert.IsType<double>(window.FindResource("App.ThumbWidth"));
                    var thumbHeight = Assert.IsType<double>(window.FindResource("App.ThumbHeight"));
                    var rowHeight = Assert.IsType<double>(window.FindResource("App.PageRowHeight"));
                    var gap = Assert.IsType<double>(window.FindResource("App.ThumbGap"));
                    if (waitForSnapshots)
                    {
                        ViewerTestHost.Until(() => HasImages(list, pageCount), 20000);
                    }
                    else
                    {
                        Assert.False(Assert.IsType<PageThumbnail>(list.Items[pageCount - 1]).HasImage);
                    }

                    ViewerTestHost.Until(() => list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem, 10000);

                    AssertColumns(list, 1, thumbWidth, thumbHeight, rowHeight, gap);
                    WidenUntil(window, pane, list, 2, thumbWidth, gap);
                    AssertColumns(list, 2, thumbWidth, thumbHeight, rowHeight, gap);
                    WidenUntil(window, pane, list, 3, thumbWidth, gap);
                    AssertColumns(list, 3, thumbWidth, thumbHeight, rowHeight, gap);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static void WidenUntil(
        SurfaceHostWindow window,
        ColumnDefinition pane,
        ListBox list,
        int columns,
        double thumbWidth,
        double gap)
    {
        var needed = columns * thumbWidth + (columns - 1) * gap;
        var limit = window.ActualWidth - thumbWidth;
        while (list.ActualWidth < needed && pane.ActualWidth < limit)
        {
            pane.Width = new GridLength(pane.ActualWidth + thumbWidth);
            window.UpdateLayout();
        }

        ViewerTestHost.Until(() => SameRow(list, 0, columns - 1), 5000);
    }

    private static void AssertColumns(
        ListBox list,
        int columns,
        double thumbWidth,
        double thumbHeight,
        double rowHeight,
        double gap)
    {
        list.UpdateLayout();
        for (var index = 0; index < columns; index++)
        {
            var item = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(index));
            var thumb = Assert.IsType<PageThumbnail>(item.Content);
            Assert.Equal(index + 1, thumb.Number);
            var grid = Assert.IsType<Grid>(FindThumbGrid(item));
            Assert.Equal(thumbWidth, grid.Width);
            Assert.Equal(thumbHeight, grid.Height);
            Assert.Equal(thumbWidth, grid.ActualWidth);
            Assert.Equal(thumbHeight, grid.ActualHeight);
        }

        var first = Origin(list, 0);
        for (var index = 1; index < columns; index++)
        {
            var next = Origin(list, index);
            Assert.Equal(first.Y, next.Y, 1);
            Assert.Equal(first.X + index * (thumbWidth + gap), next.X, 1);
        }

        if (columns == 1)
        {
            var second = Origin(list, 1);
            Assert.Equal(first.Y + rowHeight + gap, second.Y, 1);
            Assert.Equal(first.X, second.X, 1);
        }
        else
        {
            var wrapped = Origin(list, columns);
            Assert.Equal(first.Y + rowHeight + gap, wrapped.Y, 1);
            Assert.Equal(first.X, wrapped.X, 1);
        }
    }

    private static bool HasImages(ListBox list, int count)
    {
        if (list.Items.Count < count)
        {
            return false;
        }

        for (var index = 0; index < count; index++)
        {
            if (!Assert.IsType<PageThumbnail>(list.Items[index]).HasImage)
            {
                return false;
            }
        }

        return true;
    }

    private static bool SameRow(ListBox list, int first, int second)
    {
        if (list.ItemContainerGenerator.ContainerFromIndex(first) is not ListBoxItem
            || list.ItemContainerGenerator.ContainerFromIndex(second) is not ListBoxItem)
        {
            return false;
        }

        return Math.Abs(Origin(list, first).Y - Origin(list, second).Y) < 1;
    }

    private static Point Origin(ListBox list, int index)
    {
        var item = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(index));
        return item.TransformToAncestor(list).Transform(new Point(0, 0));
    }

    private static Grid? FindThumbGrid(DependencyObject root)
    {
        if (root is Grid grid && grid.Children.Count == 2)
        {
            return grid;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FindThumbGrid(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }
}
