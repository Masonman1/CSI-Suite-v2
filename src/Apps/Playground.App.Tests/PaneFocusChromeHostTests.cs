using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class PaneFocusChromeHostTests
{
    [Fact]
    public void Activating_the_other_pane_of_the_same_document_keeps_navigation_and_the_property_bar()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, "One", 2);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var primaryView = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var otherView = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    ViewerTestHost.Until(() => otherView.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var bar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = "9";
                    var list = window.CurrentPageList;
                    var thumb = Assert.IsType<PageThumbnail>(list.Items[0]);
                    Activate(primaryView);
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "1");
                    Assert.Same(session, window.Session);
                    Assert.Same(thumb, Assert.IsType<PageThumbnail>(list.Items[0]));
                    Assert.Equal("9", thickness.Text);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    AssertBrush(window, "SplitVerticalButton", active: true);
                    Activate(otherView);
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2");
                    Assert.Same(session, window.Session);
                    Assert.Same(thumb, Assert.IsType<PageThumbnail>(list.Items[0]));
                    Assert.Equal("9", thickness.Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    AssertBrush(window, "SplitVerticalButton", active: true);
                }
                finally
                {
                    Close(window);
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
    public void Activating_the_other_pane_of_a_different_document_refills_navigation()
    {
        var settings = TempFiles.NewPath();
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(first, "One", 2);
            Write(second, "Two", 1);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, first);
                try
                {
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    Open(window, second);
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var primary = Assert.IsType<Grid>(grid.Children[0]);
                    var otherView = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    ViewerTestHost.Until(() => otherView.RenderSize.Width > 0 && secondSession.Pages[1].IsRendered);
                    ClickTab(Strip(primary), 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession) && firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    var list = window.CurrentPageList;
                    Assert.Equal(2, list.Items.Count);
                    var thumb = Assert.IsType<PageThumbnail>(list.Items[0]);
                    Activate(otherView);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, secondSession) && secondSession.Pages[1].IsRendered);
                    Assert.Same(secondSession, window.Session);
                    list = window.CurrentPageList;
                    Assert.Single(list.Items);
                    Assert.NotSame(thumb, Assert.IsType<PageThumbnail>(list.Items[0]));
                    Assert.Equal("/ 1", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                }
                finally
                {
                    Close(window);
                }
            });
        }
        finally
        {
            Cleanup(settings, first, second);
        }
    }

    [Fact]
    public void Clicking_an_unselected_tab_in_the_other_pane_fills_navigation_only_for_the_new_focused_session()
    {
        var settings = TempFiles.NewPath();
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(first, "One", 2);
            Write(second, "Two", 1);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, first);
                try
                {
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    Open(window, second);
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var primary = Assert.IsType<Grid>(grid.Children[0]);
                    var other = Assert.IsType<Grid>(grid.Children[1]);
                    var otherView = ViewerTestHost.PaneView(other);
                    ViewerTestHost.Until(() => otherView.RenderSize.Width > 0 && secondSession.Pages[1].IsRendered);
                    ClickTab(Strip(primary), 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession) && firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    var list = window.CurrentPageList;
                    Assert.Equal(2, list.Items.Count);
                    var thumb = Assert.IsType<PageThumbnail>(list.Items[0]);
                    ClickTab(Strip(other), 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession) && SessionAt(Strip(other), 0) == firstSession && firstSession.Pages[1].IsRendered);
                    Assert.Same(firstSession, window.Session);
                    Assert.Equal(2, list.Items.Count);
                    Assert.Same(thumb, Assert.IsType<PageThumbnail>(list.Items[0]));
                    Assert.Equal("/ 2", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    ViewerTestHost.Until(() => firstSession.Pages[1].IsRendered);
                    Assert.Same(thumb, Assert.IsType<PageThumbnail>(list.Items[0]));
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                }
                finally
                {
                    Close(window);
                }
            });
        }
        finally
        {
            Cleanup(settings, first, second);
        }
    }

    [Fact]
    public void Changing_the_focused_document_and_closing_it_still_refresh_navigation_and_the_property_bar()
    {
        var settings = TempFiles.NewPath();
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(first, "One", 2);
            Write(second, "Two", 1);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, first);
                try
                {
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    var list = window.CurrentPageList;
                    Assert.Equal(2, list.Items.Count);
                    var firstThumb = Assert.IsType<PageThumbnail>(list.Items[0]);
                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var bar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = "9";
                    Open(window, second);
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => secondSession.Pages.ContainsKey(1) && secondSession.Pages[1].IsRendered);
                    Assert.Same(secondSession, window.Session);
                    list = window.CurrentPageList;
                    Assert.Single(list.Items);
                    Assert.NotSame(firstThumb, Assert.IsType<PageThumbnail>(list.Items[0]));
                    Assert.Equal("/ 1", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.NotEqual("9", thickness.Text);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    CloseTab(Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane"))), 1);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession) && firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    Assert.Same(firstSession, window.Session);
                    list = window.CurrentPageList;
                    Assert.Equal(2, list.Items.Count);
                    Assert.Equal("/ 2", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                }
                finally
                {
                    Close(window);
                }
            });
        }
        finally
        {
            Cleanup(settings, first, second);
        }
    }

    private static SurfaceHostWindow OpenHost(string settings, string path)
    {
        var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
        window.Show();
        WaitForSelect(window);
        Open(window, path);
        return window;
    }

    private static void Open(SurfaceHostWindow window, string path)
    {
        var opening = window.OpenDocumentAsync(path);
        ViewerTestHost.Until(() => opening.IsCompleted, 10000);
        opening.GetAwaiter().GetResult();
    }

    private static void Close(SurfaceHostWindow window)
    {
        window.Close();
        ViewerTestHost.Await(window.PlacementSaved);
    }

    private static TabControl Strip(Grid pane)
    {
        return Assert.Single(pane.Children.OfType<TabControl>());
    }

    private static TabItem TabAt(TabControl strip, int index)
    {
        return Assert.IsType<TabItem>(strip.Items[index]);
    }

    private static DocumentSession SessionAt(TabControl strip, int index)
    {
        return Assert.IsType<DocumentSession>(TabAt(strip, index).Tag);
    }

    private static void ClickTab(TabControl strip, int index)
    {
        var tab = TabAt(strip, index);
        var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
        };
        tab.RaiseEvent(down);
        tab.IsSelected = true;
    }

    private static void CloseTab(TabControl strip, int index)
    {
        CloseButton(TabAt(strip, index)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static Button CloseButton(TabItem tab)
    {
        return Assert.IsType<Button>(Header(tab).Children[2]);
    }

    private static StackPanel Header(TabItem tab)
    {
        tab.ApplyTemplate();
        tab.UpdateLayout();
        return Assert.IsType<StackPanel>(FindHeader(tab));
    }

    private static StackPanel? FindHeader(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is StackPanel panel && panel.Children.Count >= 3)
            {
                return panel;
            }

            if (FindHeader(child) is StackPanel nested)
            {
                return nested;
            }
        }

        return null;
    }

    private static void Activate(SurfacePageView view)
    {
        var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseDownEvent
        };
        view.RaiseEvent(down);
    }

    private static void AssertBrush(SurfaceHostWindow window, string name, bool active)
    {
        var button = Assert.IsType<Button>(window.FindName(name));
        var expected = Assert.IsType<SolidColorBrush>(window.FindResource(active ? "App.ActiveTool" : "App.ToolBackground"));
        ViewerTestHost.Until(() => ReferenceEquals(button.Background, expected));
        Assert.Same(expected, button.Background);
    }

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }

    private static void Write(string path, string text, int pages)
    {
        var builder = PdfDocumentBuilder.Create();
        for (var page = 0; page < pages; page++)
        {
            builder.AddPage(item => item.AddText(text, 72, 520, "Helvetica", 12));
        }

        builder.Save(path);
    }

    private static void Cleanup(string settings, string first, string second)
    {
        TempFiles.Delete(settings);
        if (File.Exists(first))
        {
            File.Delete(first);
        }

        if (File.Exists(second))
        {
            File.Delete(second);
        }
    }
}
