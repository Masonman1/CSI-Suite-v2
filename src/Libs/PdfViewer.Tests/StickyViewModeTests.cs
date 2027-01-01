using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class StickyViewModeTests
{
    [Fact]
    public void Exactly_one_view_mode_is_grey_after_each_mode_click()
    {
        WithHost((window, primary, _) =>
        {
            AssertOneMode(window, "SinglePageButton");

            Click(window, "SplitHorizontalButton");
            WaitForSplit(window);
            AssertOneMode(window, "SplitHorizontalButton");

            Click(window, "SplitVerticalButton");
            window.UpdateLayout();
            AssertOneMode(window, "SplitVerticalButton");

            Click(window, "ScrollingPagesButton");
            WaitForContinuous(window, primary);
            AssertOneMode(window, "ScrollingPagesButton");

            Click(window, "SinglePageButton");
            WaitForSingle(window, primary);
            AssertOneMode(window, "SinglePageButton");
        });
    }

    [Fact]
    public void Single_page_clears_split_and_leaves_continuous()
    {
        WithHost((window, primary, _) =>
        {
            Click(window, "SplitVerticalButton");
            WaitForSplit(window);
            Click(window, "SinglePageButton");
            window.UpdateLayout();
            var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
            Assert.Single(grid.Children);
            WaitForSingle(window, primary);
            AssertOneMode(window, "SinglePageButton");

            Click(window, "ScrollingPagesButton");
            WaitForContinuous(window, primary);
            Click(window, "SinglePageButton");
            WaitForSingle(window, primary);
            Assert.Equal(Visibility.Visible, primary.Visibility);
            AssertOneMode(window, "SinglePageButton");
        });
    }

    [Fact]
    public void Auto_fit_fits_never_stays_grey_and_leaves_the_mode_unchanged()
    {
        WithHost((window, primary, session) =>
        {
            AssertOneMode(window, "SinglePageButton");
            primary.ZoomIn();
            Click(window, "OneFullPageButton");
            ViewerTestHost.Until(() => Fitted(primary, session, 1));
            Assert.False(IsActive(window, "OneFullPageButton"));
            AssertOneMode(window, "SinglePageButton");

            Click(window, "ScrollingPagesButton");
            WaitForContinuous(window, primary);
            Click(window, "OneFullPageButton");
            Assert.False(IsActive(window, "OneFullPageButton"));
            AssertOneMode(window, "ScrollingPagesButton");
            Assert.Equal(Visibility.Collapsed, primary.Visibility);
        });
    }

    [Fact]
    public void Tab_switch_and_open_do_not_change_the_view_mode()
    {
        WithHost((window, primary, _) =>
        {
            Click(window, "ScrollingPagesButton");
            WaitForContinuous(window, primary);
            AssertOneMode(window, "ScrollingPagesButton");

            var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                Write(second, 2);
                var opening = window.OpenDocumentAsync(second);
                ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                opening.GetAwaiter().GetResult();
                WaitForContinuous(window, primary);
                AssertOneMode(window, "ScrollingPagesButton");

                var strip = DocumentPaneTabs.HostStrip(window);
                DocumentPaneTabs.SelectTab(strip, 0);
                WaitForContinuous(window, primary);
                AssertOneMode(window, "ScrollingPagesButton");

                DocumentPaneTabs.SelectTab(strip, 1);
                WaitForContinuous(window, primary);
                AssertOneMode(window, "ScrollingPagesButton");
            }
            finally
            {
                if (File.Exists(second))
                {
                    File.Delete(second);
                }
            }
        });
    }

    [Fact]
    public void Failed_split_keeps_the_current_mode()
    {
        var settings = Path.Combine(Path.GetTempPath(), "csi-view-mode-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(settings);
                try
                {
                    WaitForActive(window, "NavSelectButton");
                    AssertOneMode(window, "SinglePageButton");
                    Click(window, "SplitVerticalButton");
                    window.UpdateLayout();
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    Assert.Single(grid.Children);
                    AssertOneMode(window, "SinglePageButton");
                    Assert.False(IsActive(window, "SplitVerticalButton"));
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
            var folder = Path.GetDirectoryName(settings);
            if (folder is not null && Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public void Layout_group_buttons_are_single_split_horizontal_split_vertical_continuous_then_auto_fit()
    {
        WithHost((window, _, _) =>
        {
            var group = Assert.IsType<StackPanel>(window.FindName("LayoutGroup"));
            Assert.Equal(5, group.Children.Count);
            Assert.Equal("SinglePageButton", Assert.IsType<Button>(group.Children[0]).Name);
            Assert.Equal("SplitHorizontalButton", Assert.IsType<Button>(group.Children[1]).Name);
            Assert.Equal("SplitVerticalButton", Assert.IsType<Button>(group.Children[2]).Name);
            Assert.Equal("ScrollingPagesButton", Assert.IsType<Button>(group.Children[3]).Name);
            Assert.Equal("OneFullPageButton", Assert.IsType<Button>(group.Children[4]).Name);
        });
    }

    private static void WithHost(Action<SurfaceHostWindow, SurfacePageView, DocumentSession> body)
    {
        var settings = Path.Combine(Path.GetTempPath(), "csi-view-mode-" + Guid.NewGuid().ToString("N"), "ui.json");
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 3);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(settings);
                try
                {
                    WaitForActive(window, "NavSelectButton");
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    body(window, primary, session);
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
            var folder = Path.GetDirectoryName(settings);
            if (folder is not null && Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }

            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static void Click(SurfaceHostWindow window, string name)
    {
        Assert.IsType<Button>(window.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static void WaitForActive(SurfaceHostWindow window, string name)
    {
        ViewerTestHost.Until(() => IsActive(window, name));
    }

    private static bool IsActive(SurfaceHostWindow window, string name)
    {
        var button = Assert.IsType<Button>(window.FindName(name));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        return ReferenceEquals(button.Background, active);
    }

    private static void AssertOneMode(SurfaceHostWindow window, string selected)
    {
        var names = new[] { "SinglePageButton", "SplitHorizontalButton", "SplitVerticalButton", "ScrollingPagesButton" };
        var count = 0;
        foreach (var name in names)
        {
            if (IsActive(window, name))
            {
                count++;
                Assert.Equal(selected, name);
            }
        }

        Assert.Equal(1, count);
        Assert.False(IsActive(window, "OneFullPageButton"));
    }

    private static void WaitForSplit(SurfaceHostWindow window)
    {
        var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
        ViewerTestHost.Until(() => grid.Children.Count == 3);
        window.UpdateLayout();
    }

    private static void WaitForContinuous(SurfaceHostWindow window, SurfacePageView primary)
    {
        ViewerTestHost.Until(() => primary.Visibility == Visibility.Collapsed, 10000);
        window.UpdateLayout();
    }

    private static void WaitForSingle(SurfaceHostWindow window, SurfacePageView primary)
    {
        ViewerTestHost.Until(() => primary.Visibility == Visibility.Visible, 10000);
        window.UpdateLayout();
    }

    private static bool Fitted(SurfacePageView view, DocumentSession session, int page)
    {
        var size = session.PageSize(page);
        var zoom = view.Zoom();
        var fittedWidth = zoom * size.Width;
        var fittedHeight = zoom * size.Height;
        return fittedWidth <= view.RenderSize.Width + 1
            && fittedHeight <= view.RenderSize.Height + 1
            && (Math.Abs(fittedWidth - view.RenderSize.Width) < 1.5
                || Math.Abs(fittedHeight - view.RenderSize.Height) < 1.5);
    }

    private static void Write(string path, int pages)
    {
        var builder = PdfDocumentBuilder.Create();
        for (var page = 0; page < pages; page++)
        {
            builder.AddPage(item => item.AddText((page + 1).ToString(), 72, 520, "Helvetica", 12));
        }

        builder.Save(path);
    }
}
