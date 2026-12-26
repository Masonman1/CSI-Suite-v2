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

public sealed class DocumentTabHostTests
{
    [Fact]
    public void Single_pane_lists_every_open_document_and_clicking_a_tab_shows_that_document()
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
                    Assert.NotSame(firstSession, secondSession);
                    var strip = Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane")));
                    Assert.Equal(2, strip.Items.Count);
                    Assert.Same(secondSession, SessionAt(strip, 1));
                    window.UpdateLayout();
                    Assert.Equal(Assert.IsType<SolidColorBrush>(window.FindResource("App.ToolBackground")).Color, Assert.IsType<SolidColorBrush>(TabAt(strip, 0).Background).Color);
                    Assert.Equal(Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool")).Color, Assert.IsType<SolidColorBrush>(TabAt(strip, 1).Background).Color);
                    ClickTab(strip, 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession) && firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    Assert.Same(firstSession, window.Session);
                    Assert.Equal("/ 2", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    ClickTab(strip, 1);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, secondSession));
                    Assert.Equal("/ 1", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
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
    public void Split_gives_each_pane_a_tab_strip_and_the_new_pane_shows_the_active_page()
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
                    Open(window, second);
                    ClickTab(Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane"))), 0);
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2");
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var primary = Assert.IsType<Grid>(grid.Children[0]);
                    var other = Assert.IsType<Grid>(grid.Children[1]);
                    Assert.Equal(2, Strip(primary).Items.Count);
                    Assert.Equal(2, Strip(other).Items.Count);
                    var secondView = ViewerTestHost.PaneView(other);
                    ViewerTestHost.Until(() => secondView.RenderSize.Width > 0 && firstSession.Pages.ContainsKey(2) && firstSession.Pages[2].IsRendered);
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Same(firstSession, window.Session);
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
    public void Clicking_a_tab_rebinds_only_that_pane()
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
                    var otherZoom = otherView.Zoom();
                    ClickTab(Strip(primary), 0);
                    ViewerTestHost.Until(() => firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    Assert.Equal(otherZoom, otherView.Zoom());
                    Assert.True(secondSession.Pages[1].IsRendered);
                    Assert.Same(secondSession, SessionAt(Strip(other), 1));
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
    public void Opening_a_document_without_a_split_binds_session_chrome_property_bar_and_tool_from_the_finished_state()
    {
        var settings = TempFiles.NewPath();
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(first, "One", 2);
            Write(second, "Two", 3);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Open(window, first);
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    Assert.Same(firstSession, window.Session);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 2", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.False(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("OneFullPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.NotNull(firstSession.Pages[1].Tool);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Open(window, second);
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && secondSession.Pages.ContainsKey(1) && secondSession.Pages[1].IsRendered);
                    var strip = Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane")));
                    Assert.Equal(2, strip.Items.Count);
                    Assert.Same(firstSession, SessionAt(strip, 0));
                    Assert.Same(secondSession, SessionAt(strip, 1));
                    Assert.Same(secondSession, window.Session);
                    Assert.Equal(2, firstSession.PageCount);
                    Assert.NotNull(firstSession.Path);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 3", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.False(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("OneFullPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.NotNull(secondSession.Pages[1].Tool);
                    Assert.True(secondSession.Pages[1].IsRendered);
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
    public void Opening_a_document_while_split_adds_a_tab_to_every_pane_and_binds_only_the_focused_pane()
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
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    Assert.Equal(3, grid.Children.Count);
                    var primaryView = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => primaryView.RenderSize.Width > 0 && firstSession.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Open(window, second);
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    var other = Assert.IsType<Grid>(grid.Children[1]);
                    var otherView = ViewerTestHost.PaneView(other);
                    ViewerTestHost.Until(() => otherView.RenderSize.Width > 0 && secondSession.Pages.ContainsKey(1) && secondSession.Pages[1].IsRendered);
                    Assert.Equal(3, grid.Children.Count);
                    Assert.Equal(2, Strip(Assert.IsType<Grid>(grid.Children[0])).Items.Count);
                    Assert.Equal(2, Strip(other).Items.Count);
                    Assert.Same(secondSession, window.Session);
                    Assert.Equal(2, firstSession.PageCount);
                    Assert.NotNull(firstSession.Path);
                    Assert.True(firstSession.Pages[1].IsRendered);
                    Assert.Same(firstSession, SessionAt(Strip(Assert.IsType<Grid>(grid.Children[0])), 0));
                    Assert.Same(secondSession, SessionAt(Strip(other), 1));
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 1", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.NotNull(secondSession.Pages[1].Tool);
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
    public void Closing_a_tab_unbinds_that_pane_and_closes_the_session_when_no_tab_references_it()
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
                    ClickTab(Strip(primary), 0);
                    ViewerTestHost.Until(() => firstSession.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    CloseTab(Strip(other), 1);
                    var otherView = ViewerTestHost.PaneView(other);
                    ViewerTestHost.Until(() => otherView.RenderSize.Width > 0 && firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    Assert.Equal(1, Strip(other).Items.Count);
                    Assert.Equal(2, Strip(primary).Items.Count);
                    Assert.Same(firstSession, SessionAt(Strip(other), 0));
                    Assert.Same(firstSession, window.Session);
                    Assert.Same(secondSession.Path, secondSession.Path);
                    Assert.Equal(1, secondSession.PageCount);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 2", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.NotNull(firstSession.Pages[1].Tool);
                    CloseTab(Strip(primary), 1);
                    ViewerTestHost.Until(() => Strip(primary).Items.Count == 1);
                    Assert.Equal(1, Strip(primary).Items.Count);
                    Assert.Equal(1, Strip(other).Items.Count);
                    Assert.Null(secondSession.Path);
                    Assert.Equal(0, secondSession.PageCount);
                    Assert.Same(firstSession, window.Session);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.NotNull(firstSession.Pages[1].Tool);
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
    public void Closing_the_active_non_last_tab_in_a_focused_split_pane_shows_the_remaining_tab()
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
                    var other = Assert.IsType<Grid>(grid.Children[1]);
                    var otherView = ViewerTestHost.PaneView(other);
                    ViewerTestHost.Until(() => otherView.RenderSize.Width > 0 && secondSession.Pages.ContainsKey(1) && secondSession.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    CloseTab(Strip(other), 1);
                    ViewerTestHost.Until(() => otherView.RenderSize.Width > 0 && firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    Assert.Equal(3, grid.Children.Count);
                    Assert.Single(Strip(other).Items);
                    Assert.Equal(2, Strip(Assert.IsType<Grid>(grid.Children[0])).Items.Count);
                    Assert.Same(firstSession, SessionAt(Strip(other), 0));
                    Assert.Same(firstSession, window.Session);
                    Assert.Equal(1, secondSession.PageCount);
                    Assert.NotNull(secondSession.Path);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 2", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.NotNull(firstSession.Pages[1].Tool);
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
    public void Closing_a_non_last_tab_without_a_split_shows_the_remaining_tab()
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
                    var strip = Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane")));
                    CloseTab(strip, 1);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession) && firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    Assert.Single(strip.Items);
                    Assert.Same(firstSession, window.Session);
                    Assert.Null(secondSession.Path);
                    Assert.Equal(0, secondSession.PageCount);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 2", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.False(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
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
    public void Activating_the_other_pane_in_a_split_switches_session_chrome_and_tools()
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
                    var primaryView = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var otherView = ViewerTestHost.PaneView(other);
                    ViewerTestHost.Until(() => otherView.RenderSize.Width > 0 && secondSession.Pages.ContainsKey(1) && secondSession.Pages[1].IsRendered);
                    ClickTab(Strip(primary), 0);
                    ViewerTestHost.Until(() => firstSession.Pages.ContainsKey(1) && firstSession.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && firstSession.Pages.ContainsKey(2) && firstSession.Pages[2].IsRendered);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Activate(otherView);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, secondSession) && secondSession.Pages[1].IsRendered);
                    Assert.Same(secondSession, window.Session);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 1", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.False(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.NotNull(secondSession.Pages[1].Tool);
                    Activate(primaryView);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession) && firstSession.Pages.ContainsKey(2) && firstSession.Pages[2].IsRendered);
                    Assert.Same(firstSession, window.Session);
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 2", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.NotNull(firstSession.Pages[2].Tool);
                    ClickTab(Strip(other), 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession) && SessionAt(Strip(other), 0) == firstSession);
                    Assert.Same(firstSession, window.Session);
                    Assert.Same(firstSession, SessionAt(Strip(other), 0));
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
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
    public void Activating_the_other_pane_of_the_same_document_updates_page_chrome_without_ending_the_session()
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
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Activate(primaryView);
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "1");
                    Assert.Same(session, window.Session);
                    Assert.Equal(2, session.PageCount);
                    Assert.NotNull(session.Path);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 2", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.False(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Activate(otherView);
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2");
                    Assert.Same(session, window.Session);
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 2", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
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
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Unsplit_finishes_a_session_that_no_longer_has_a_tab()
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
                    CloseTab(Strip(primary), 1);
                    Assert.Equal(1, secondSession.PageCount);
                    Assert.IsType<Button>(window.FindName("UnsplitButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => secondSession.PageCount == 0);
                    Assert.Null(secondSession.Path);
                    Assert.Equal(0, secondSession.PageCount);
                    Assert.Same(firstSession, window.Session);
                    Assert.Equal(1, Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane"))).Items.Count);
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
    public void Window_close_finishes_every_remaining_session()
    {
        var settings = TempFiles.NewPath();
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(first, "One", 1);
            Write(second, "Two", 1);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, first);
                var firstSession = Assert.IsType<DocumentSession>(window.Session);
                Open(window, second);
                var secondSession = Assert.IsType<DocumentSession>(window.Session);
                Close(window);
                Assert.Null(firstSession.Path);
                Assert.Equal(0, firstSession.PageCount);
                Assert.Null(secondSession.Path);
                Assert.Equal(0, secondSession.PageCount);
            });
        }
        finally
        {
            Cleanup(settings, first, second);
        }
    }

    [Fact]
    public void Failed_open_after_the_session_is_tabbed_finishes_that_session()
    {
        var settings = TempFiles.NewPath();
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(first, "One", 1);
            Write(second, "Two", 1);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, first);
                try
                {
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Await(new UIPersistence(settings).SaveAsync("View.Primary." + second, "{"));
                    Open(window, second);
                    Assert.NotEqual(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    Assert.Same(firstSession, window.Session);
                    Assert.Equal(1, firstSession.PageCount);
                    Assert.NotNull(firstSession.Path);
                    var strip = Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane")));
                    Assert.Equal(1, strip.Items.Count);
                    Assert.Same(firstSession, SessionAt(strip, 0));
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
    public void Closing_the_last_tab_in_a_split_pane_closes_the_empty_split()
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
                    Assert.Equal(3, grid.Children.Count);
                    var other = Assert.IsType<Grid>(grid.Children[1]);
                    CloseTab(Strip(other), 1);
                    CloseTab(Strip(other), 0);
                    ViewerTestHost.Until(() => grid.Children.Count == 1);
                    Assert.Single(grid.Children);
                    Assert.Same(secondSession, window.Session);
                    Assert.Equal(2, Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane"))).Items.Count);
                    Assert.True(Assert.IsType<Button>(window.FindName("SplitVerticalButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 1", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.Equal(2, firstSession.PageCount);
                    Assert.Equal(1, secondSession.PageCount);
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
    public void Closing_the_last_tab_in_the_primary_pane_keeps_the_remaining_split_document()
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
                    Open(window, second);
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var primary = Assert.IsType<Grid>(grid.Children[0]);
                    CloseTab(Strip(primary), 1);
                    CloseTab(Strip(primary), 0);
                    ViewerTestHost.Until(() => grid.Children.Count == 1 && ReferenceEquals(window.Session, secondSession));
                    Assert.Single(grid.Children);
                    Assert.Same(secondSession, window.Session);
                    Assert.Equal(2, Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane"))).Items.Count);
                    Assert.False(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 1", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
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
    public void Chrome_enables_page_view_and_split_buttons_from_session_and_split()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, "One", 2);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    Assert.False(Assert.IsType<Button>(window.FindName("OneFullPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).IsEnabled);
                    Assert.False(Assert.IsType<MenuItem>(window.FindName("FitWidth")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("SplitVerticalButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("SplitHorizontalButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    window.Show();
                    WaitForSelect(window);
                    Open(window, path);
                    Assert.True(Assert.IsType<Button>(window.FindName("OneFullPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).IsEnabled);
                    Assert.True(Assert.IsType<MenuItem>(window.FindName("FitWidth")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("SplitVerticalButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("SplitHorizontalButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.True(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.IsType<Button>(window.FindName("UnsplitButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.False(Assert.IsType<Button>(window.FindName("UnsplitButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("OneFullPageButton")).IsEnabled);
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
    public void Toggling_single_page_and_continuous_updates_page_buttons_and_property_bar_from_the_finished_view()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, "One", 3);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Collapsed && session.Pages.ContainsKey(2), 10000);
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 3", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Visible && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered, 10000);
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 3", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.NotNull(session.Pages[2].Tool);
                    Assert.True(session.Pages[2].IsRendered);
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
    public void Fitting_width_and_one_full_page_update_page_buttons_and_property_bar_from_the_finished_view()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, "One", 3);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.IsType<MenuItem>(window.FindName("FitWidth")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    ViewerTestHost.Until(() => Math.Abs(view.RenderSize.Width - (session.PageSize(2).Width * view.Zoom())) < 0.001);
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 3", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    view.ZoomIn();
                    Assert.IsType<Button>(window.FindName("OneFullPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() =>
                    {
                        var size = session.PageSize(2);
                        var zoom = view.Zoom();
                        var fittedWidth = zoom * size.Width;
                        var fittedHeight = zoom * size.Height;
                        return fittedWidth <= view.RenderSize.Width + 1
                            && fittedHeight <= view.RenderSize.Height + 1
                            && (Math.Abs(fittedWidth - view.RenderSize.Width) < 1.5
                                || Math.Abs(fittedHeight - view.RenderSize.Height) < 1.5);
                    });
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Collapsed && session.Pages.ContainsKey(2), 10000);
                    Assert.IsType<Button>(window.FindName("OneFullPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Visible && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered, 10000);
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 3", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.NotNull(session.Pages[2].Tool);
                    Assert.True(session.Pages[2].IsRendered);
                    var fittedSize = session.PageSize(2);
                    var fittedZoom = view.Zoom();
                    Assert.True(fittedZoom * fittedSize.Width <= view.RenderSize.Width + 1);
                    Assert.True(fittedZoom * fittedSize.Height <= view.RenderSize.Height + 1);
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
    public void Changing_a_property_bar_value_updates_page_buttons_and_the_attached_tool_from_the_finished_state()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, "One", 3);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var bar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    var thickness = Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
                    thickness.Text = InvariantNumber.Text(6);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() =>
                    {
                        try
                        {
                            return File.Exists(settings)
                                && File.ReadAllText(settings).Contains("\"Surface.Rectangle.Thickness\":\"" + InvariantNumber.Text(6) + "\"", StringComparison.Ordinal)
                                && thickness.Text == InvariantNumber.Text(6)
                                && session.Pages[2].Tool is not null;
                        }
                        catch (IOException)
                        {
                            return false;
                        }
                    });
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 3", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    Assert.NotNull(session.Pages[2].Tool);
                    Assert.True(session.Pages[2].IsRendered);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    Assert.True(session.Pages[2].Pending);
                    view.Move(ViewPoint(view, new Point(90, 80)));
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var drawn = Assert.IsType<RectangleMarkup>(Assert.Single(session.Pages[2].Layer.Items));
                    Assert.Equal(6, drawn.Thickness);
                    Assert.True(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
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
    public void Closing_the_final_tab_shows_the_empty_state()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, "One", 1);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var strip = Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane")));
                    Assert.Equal(1, strip.Items.Count);
                    CloseTab(strip, 0);
                    ViewerTestHost.Until(() => window.Session is null && strip.Items.Count == 0);
                    Assert.Null(window.Session);
                    Assert.False(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("OneFullPageButton")).IsEnabled);
                    Assert.False(Assert.IsType<Button>(window.FindName("SplitVerticalButton")).IsEnabled);
                    Assert.False(Assert.IsType<MenuItem>(window.FindName("FitWidth")).IsEnabled);
                    Assert.Equal(string.Empty, Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Empty(Assert.IsType<ListBox>(window.FindName("PageList")).Items);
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
    public void Dirty_indicator_and_close_button_appear_on_each_tab()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, "One", 1);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, path);
                try
                {
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var strip = Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane")));
                    var tab = TabAt(strip, 0);
                    var close = CloseButton(tab);
                    var mark = Assert.IsType<System.Windows.Shapes.Path>(close.Content);
                    window.UpdateLayout();
                    Assert.Equal(new Thickness(0), close.BorderThickness);
                    Assert.Equal(new Thickness(8, 0, 0, 0), close.Margin);
                    Assert.Equal(new Thickness(8, 4, 7, 4), tab.Padding);
                    Assert.Equal(Assert.IsType<double>(window.FindResource("App.CloseButtonSize")), close.Width);
                    Assert.Equal(Assert.IsType<double>(window.FindResource("App.CloseButtonSize")), close.Height);
                    Assert.Equal(tab.Height, Assert.IsType<double>(window.FindResource("App.NavControlHeight")) + tab.Padding.Top + tab.Padding.Bottom);
                    Assert.Equal(Assert.IsType<double>(window.FindResource("App.CloseButtonGlyphSize")), mark.Width);
                    Assert.Equal(Assert.IsType<double>(window.FindResource("App.CloseButtonGlyphSize")), mark.Height);
                    Assert.Equal(HorizontalAlignment.Center, mark.HorizontalAlignment);
                    Assert.Equal(VerticalAlignment.Center, mark.VerticalAlignment);
                    Assert.Equal(Color.FromRgb(0xE8, 0xE8, 0xE8), Assert.IsType<SolidColorBrush>(close.Background).Color);
                    Assert.Equal(Color.FromRgb(0x1A, 0x1A, 0x1A), Assert.IsType<SolidColorBrush>(mark.Stroke).Color);
                    var markOrigin = mark.TranslatePoint(new Point(0, 0), close);
                    Assert.Equal((close.ActualWidth - mark.ActualWidth) / 2, markOrigin.X, 3);
                    Assert.Equal((close.ActualHeight - mark.ActualHeight) / 2, markOrigin.Y, 3);
                    var closeOrigin = close.TranslatePoint(new Point(0, 0), tab);
                    var top = closeOrigin.Y;
                    var bottom = tab.ActualHeight - close.TranslatePoint(new Point(0, close.ActualHeight), tab).Y;
                    var right = tab.ActualWidth - close.TranslatePoint(new Point(close.ActualWidth, 0), tab).X;
                    Assert.Equal(7, (tab.Height - close.Height) / 2);
                    Assert.Equal(top, bottom, 3);
                    Assert.Equal(7, top, 3);
                    Assert.Equal(7, right - tab.BorderThickness.Right, 3);
                    Assert.Equal(Assert.IsType<SolidColorBrush>(window.FindResource("App.Border")).Color, Assert.IsType<SolidColorBrush>(tab.BorderBrush).Color);
                    Assert.Equal(Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool")).Color, Assert.IsType<SolidColorBrush>(tab.Background).Color);
                    Assert.Equal(8, close.TranslatePoint(new Point(0, 0), tab).X - Title(tab).TranslatePoint(new Point(Title(tab).ActualWidth, 0), tab).X, 3);
                    var replacement = new SolidColorBrush(Color.FromRgb(0x11, 0x22, 0x33));
                    window.Resources["App.CloseButtonBackground"] = replacement;
                    Assert.Equal(replacement.Color, Assert.IsType<SolidColorBrush>(close.Background).Color);
                    window.Resources.Remove("App.CloseButtonBackground");
                    Assert.Equal(Color.FromRgb(0xE8, 0xE8, 0xE8), Assert.IsType<SolidColorBrush>(close.Background).Color);
                    Assert.False(session.IsDirty);
                    Assert.Equal(Visibility.Collapsed, DirtyMark(tab).Visibility);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(80, 90)));
                    view.Release(ViewPoint(view, new Point(140, 130)));
                    ViewerTestHost.Until(() => session.IsDirty && session.Pages[1].Layer.Items.Count == 1);
                    Assert.Equal(Visibility.Visible, DirtyMark(tab).Visibility);
                    window.UpdateLayout();
                    Assert.Equal(8, close.TranslatePoint(new Point(0, 0), tab).X - DirtyMark(tab).TranslatePoint(new Point(DirtyMark(tab).ActualWidth, 0), tab).X, 3);
                    Assert.IsType<MenuItem>(window.FindName("SaveButton")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    ViewerTestHost.Until(() => !session.IsDirty);
                    Assert.Equal(Visibility.Collapsed, DirtyMark(tab).Visibility);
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
    public void Each_tab_dirty_indicator_follows_only_that_session()
    {
        var settings = TempFiles.NewPath();
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(first, "One", 1);
            Write(second, "Two", 1);
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(settings, first);
                try
                {
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    Open(window, second);
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    var strip = Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane")));
                    ClickTab(strip, 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession));
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && firstSession.Pages[1].IsRendered);
                    Assert.Equal(Visibility.Collapsed, DirtyMark(TabAt(strip, 0)).Visibility);
                    Assert.Equal(Visibility.Collapsed, DirtyMark(TabAt(strip, 1)).Visibility);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(80, 90)));
                    view.Release(ViewPoint(view, new Point(140, 130)));
                    ViewerTestHost.Until(() => firstSession.IsDirty && firstSession.Pages[1].Layer.Items.Count == 1);
                    Assert.False(secondSession.IsDirty);
                    Assert.Equal(Visibility.Visible, DirtyMark(TabAt(strip, 0)).Visibility);
                    Assert.Equal(Visibility.Collapsed, DirtyMark(TabAt(strip, 1)).Visibility);
                    Assert.IsType<MenuItem>(window.FindName("SaveButton")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    ViewerTestHost.Until(() => !firstSession.IsDirty);
                    Assert.Equal(Visibility.Collapsed, DirtyMark(TabAt(strip, 0)).Visibility);
                    Assert.Equal(Visibility.Collapsed, DirtyMark(TabAt(strip, 1)).Visibility);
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
    public void Tab_switch_restores_that_pane_view_state_for_the_document()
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
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && firstSession.Pages[1].IsRendered && view.Zoom() > 0);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2" && firstSession.Pages.ContainsKey(2) && firstSession.Pages[2].IsRendered);
                    view.ZoomIn();
                    var zoom = view.Zoom();
                    var center = view.Center();
                    Open(window, second);
                    var strip = Strip(Assert.IsType<Grid>(window.FindName("PrimaryPane")));
                    ClickTab(strip, 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession) && Assert.IsType<TextBox>(window.FindName("PageField")).Text == "2");
                    ViewerTestHost.Until(() => Math.Abs(view.Zoom() - zoom) < 0.001);
                    Assert.Equal(zoom, view.Zoom());
                    Assert.Equal(center.X, view.Center().X, 3);
                    Assert.Equal(center.Y, view.Center().Y, 3);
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
        TabAt(strip, index).IsSelected = true;
    }

    private static void Activate(SurfacePageView view)
    {
        var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseDownEvent
        };
        view.RaiseEvent(down);
    }

    private static void CloseTab(TabControl strip, int index)
    {
        CloseButton(TabAt(strip, index)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static Button CloseButton(TabItem tab)
    {
        return Assert.IsType<Button>(Header(tab).Children[2]);
    }

    private static TextBlock Title(TabItem tab)
    {
        return Assert.IsType<TextBlock>(Header(tab).Children[0]);
    }

    private static TextBlock DirtyMark(TabItem tab)
    {
        return Assert.IsType<TextBlock>(Header(tab).Children[1]);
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

    private static Point ViewPoint(SurfacePageView view, Point page)
    {
        var camera = view.Camera();
        return new Point((page.X * camera.Zoom) + camera.PanX, (page.Y * camera.Zoom) + camera.PanY);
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

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }
}
