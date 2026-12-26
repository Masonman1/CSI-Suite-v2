using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class SplitterHostTests
{
    [Fact]
    public void Pane_splitter_sits_between_the_navigation_panel_and_the_page_area()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    window.UpdateLayout();

                    var pane = Assert.IsType<ColumnDefinition>(window.FindName("PaneColumn"));
                    var splitter = Assert.IsType<GridSplitter>(window.FindName("PaneSplitter"));
                    var expander = Assert.IsType<Expander>(window.FindName("PaneExpander"));
                    var side = Assert.IsType<Border>(window.FindName("SidePane"));
                    var page = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var width = Assert.IsType<double>(window.FindResource("App.PaneWidth"));
                    var splitterWidth = Assert.IsType<double>(window.FindResource("App.SplitterWidth"));
                    var stripWidth = Assert.IsType<double>(window.FindResource("App.PaneStripWidth"));
                    var header = HeaderToggle(expander);
                    var chevron = PaneChevron(header);

                    Assert.True(expander.IsExpanded);
                    Assert.Equal(ExpandDirection.Left, expander.ExpandDirection);
                    Assert.Same(expander, side.Parent);
                    Assert.True(side.IsVisible);
                    Assert.True(header.IsVisible);
                    Assert.Equal(stripWidth, header.ActualWidth);
                    Assert.True(header.TranslatePoint(new Point(0, 0), expander).X >= side.TranslatePoint(new Point(side.ActualWidth, 0), expander).X - 1);
                    Assert.Equal(window.FindResource("App.PaneChevronLeft"), chevron.Data);
                    Assert.Equal(Visibility.Visible, splitter.Visibility);
                    Assert.Equal(1, Grid.GetColumn(splitter));
                    Assert.Equal(2, Grid.GetColumn(Assert.IsType<Border>(VisualTreeHelper.GetParent(page))));
                    Assert.Equal(width, pane.Width.Value);
                    Assert.Equal(splitterWidth, splitter.Width);
                    Assert.True(page.ActualWidth > 0);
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
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Pane_splitter_resizes_the_navigation_panel_and_remembers_the_width()
    {
        var settings = TempFiles.NewPath();
        try
        {
            double moved = 0;
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    window.UpdateLayout();
                    var pane = Assert.IsType<ColumnDefinition>(window.FindName("PaneColumn"));
                    var splitter = Assert.IsType<GridSplitter>(window.FindName("PaneSplitter"));
                    var start = pane.ActualWidth;
                    Drag(splitter, 40, 0);
                    window.UpdateLayout();
                    Assert.True(pane.ActualWidth > start + 20);
                    moved = pane.ActualWidth;
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }

                var restored = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    restored.Show();
                    WaitForSelect(restored);
                    restored.UpdateLayout();
                    var pane = Assert.IsType<ColumnDefinition>(restored.FindName("PaneColumn"));
                    Assert.Equal(moved, pane.Width.Value, 1);
                }
                finally
                {
                    restored.Close();
                    ViewerTestHost.Await(restored.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
        }
    }

    [Fact]
    public void Hiding_the_navigation_panel_collapses_the_pane_splitter()
    {
        var path = TempFiles.NewPath();
        try
        {
            double moved = 0;
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    window.UpdateLayout();
                    var splitter = Assert.IsType<GridSplitter>(window.FindName("PaneSplitter"));
                    var expander = Assert.IsType<Expander>(window.FindName("PaneExpander"));
                    var side = Assert.IsType<Border>(window.FindName("SidePane"));
                    var page = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var pane = Assert.IsType<ColumnDefinition>(window.FindName("PaneColumn"));
                    var stripWidth = Assert.IsType<double>(window.FindResource("App.PaneStripWidth"));
                    var openWidth = page.ActualWidth;
                    var paneWidth = pane.Width.Value;
                    ClickHeader(expander);
                    window.UpdateLayout();
                    AssertCollapsed(window, expander, side, splitter, stripWidth);
                    Assert.True(page.ActualWidth > openWidth);
                    ClickHeader(expander);
                    window.UpdateLayout();
                    AssertExpanded(window, expander, side, splitter);
                    Assert.Equal(paneWidth, pane.Width.Value, 1);
                    Assert.Equal(openWidth, page.ActualWidth, 1);
                    PagesMenu(window).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    window.UpdateLayout();
                    AssertCollapsed(window, expander, side, splitter, stripWidth);
                    PagesMenu(window).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    window.UpdateLayout();
                    AssertExpanded(window, expander, side, splitter);
                    Assert.Equal(paneWidth, pane.Width.Value, 1);
                    Assert.Equal(openWidth, page.ActualWidth, 1);
                    Drag(splitter, 40, 0);
                    window.UpdateLayout();
                    moved = pane.ActualWidth;
                    Assert.True(moved > paneWidth + 20);
                    ClickHeader(expander);
                    window.UpdateLayout();
                    AssertCollapsed(window, expander, side, splitter, stripWidth);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }

                var restored = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    restored.Show();
                    WaitForSelect(restored);
                    restored.UpdateLayout();
                    var restoredExpander = Assert.IsType<Expander>(restored.FindName("PaneExpander"));
                    var restoredPane = Assert.IsType<ColumnDefinition>(restored.FindName("PaneColumn"));
                    Assert.True(restoredExpander.IsExpanded);
                    Assert.Equal(moved, restoredPane.Width.Value, 1);
                }
                finally
                {
                    restored.Close();
                    ViewerTestHost.Await(restored.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Split_view_adds_a_splitter_between_the_page_panes_and_remembers_the_ratio()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            double ratio = 0;
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    window.UpdateLayout();
                    Assert.Equal(3, grid.Children.Count);
                    Assert.Equal(3, grid.ColumnDefinitions.Count);
                    var splitter = Assert.IsType<GridSplitter>(grid.Children[2]);
                    Assert.Equal(1, Grid.GetColumn(splitter));
                    var primary = Assert.IsType<Grid>(grid.Children[0]);
                    var second = Assert.IsType<Grid>(grid.Children[1]);
                    Assert.Equal(primary.ActualWidth, second.ActualWidth, 1);
                    Drag(splitter, 50, 0);
                    window.UpdateLayout();
                    Assert.True(primary.ActualWidth > second.ActualWidth + 20);
                    ratio = primary.ActualWidth / (primary.ActualWidth + second.ActualWidth);

                    Assert.IsType<Button>(window.FindName("SplitHorizontalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    window.UpdateLayout();
                    Assert.Equal(3, grid.RowDefinitions.Count);
                    Assert.Empty(grid.ColumnDefinitions);
                    Assert.Equal(1, Grid.GetRow(splitter));
                    Assert.Equal(ratio, primary.ActualHeight / (primary.ActualHeight + second.ActualHeight), 2);

                    Assert.IsType<Button>(window.FindName("UnsplitButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    window.UpdateLayout();
                    Assert.Single(grid.Children);
                    Assert.Null(grid.Children.OfType<GridSplitter>().FirstOrDefault());
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }

                var restored = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    restored.Show();
                    WaitForSelect(restored);
                    var opening = restored.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    Assert.IsType<Button>(restored.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    restored.UpdateLayout();
                    var grid = Assert.IsType<Grid>(restored.FindName("DocumentGrid"));
                    var primary = Assert.IsType<Grid>(grid.Children[0]);
                    var second = Assert.IsType<Grid>(grid.Children[1]);
                    Assert.Equal(ratio, primary.ActualWidth / (primary.ActualWidth + second.ActualWidth), 2);
                }
                finally
                {
                    restored.Close();
                    ViewerTestHost.Await(restored.PlacementSaved);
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

    [Fact]
    public void Close_while_split_with_an_open_document_does_not_throw()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                window.Show();
                WaitForSelect(window);
                var opening = window.OpenDocumentAsync(path);
                ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                opening.GetAwaiter().GetResult();
                Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                window.UpdateLayout();
                Assert.Equal(3, Assert.IsType<Grid>(window.FindName("DocumentGrid")).Children.Count);
                window.Close();
                ViewerTestHost.Await(window.PlacementSaved);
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

    private static void Drag(GridSplitter splitter, double horizontal, double vertical)
    {
        splitter.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        splitter.RaiseEvent(new DragDeltaEventArgs(horizontal, vertical) { RoutedEvent = Thumb.DragDeltaEvent });
        splitter.RaiseEvent(new DragCompletedEventArgs(horizontal, vertical, false) { RoutedEvent = Thumb.DragCompletedEvent });
    }

    private static void ClickHeader(Expander expander)
    {
        var header = HeaderToggle(expander);
        header.IsChecked = header.IsChecked != true;
    }

    private static ToggleButton HeaderToggle(Expander expander)
    {
        expander.ApplyTemplate();
        return Assert.IsType<ToggleButton>(expander.Template.FindName("HeaderSite", expander));
    }

    private static System.Windows.Shapes.Path PaneChevron(ToggleButton header)
    {
        return Assert.IsType<System.Windows.Shapes.Path>(header.Content);
    }

    private static void AssertExpanded(
        SurfaceHostWindow window,
        Expander expander,
        Border side,
        GridSplitter splitter)
    {
        var header = HeaderToggle(expander);
        Assert.True(expander.IsExpanded);
        Assert.True(side.IsVisible);
        Assert.True(header.IsVisible);
        Assert.Equal(window.FindResource("App.PaneChevronLeft"), PaneChevron(header).Data);
        Assert.Equal(Visibility.Visible, splitter.Visibility);
    }

    private static void AssertCollapsed(
        SurfaceHostWindow window,
        Expander expander,
        Border side,
        GridSplitter splitter,
        double stripWidth)
    {
        var header = HeaderToggle(expander);
        Assert.False(expander.IsExpanded);
        Assert.False(side.IsVisible);
        Assert.True(header.IsVisible);
        Assert.Equal(stripWidth, header.ActualWidth);
        Assert.Equal(window.FindResource("App.PaneChevronRight"), PaneChevron(header).Data);
        Assert.Equal(Visibility.Collapsed, splitter.Visibility);
    }

    private static MenuItem PagesMenu(SurfaceHostWindow window)
    {
        foreach (var menu in Find<Menu>(window))
        {
            foreach (var view in menu.Items.OfType<MenuItem>())
            {
                if (!Equals(view.Header, "View"))
                {
                    continue;
                }

                foreach (var item in view.Items.OfType<MenuItem>())
                {
                    if (Equals(item.Header, "Pages"))
                    {
                        return item;
                    }
                }
            }
        }

        throw new InvalidOperationException("View Pages menu item was not found.");
    }

    private static IEnumerable<T> Find<T>(DependencyObject root)
        where T : DependencyObject
    {
        if (root is T match)
        {
            yield return match;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            foreach (var child in Find<T>(VisualTreeHelper.GetChild(root, index)))
            {
                yield return child;
            }
        }
    }

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<System.Windows.Media.SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }
}
