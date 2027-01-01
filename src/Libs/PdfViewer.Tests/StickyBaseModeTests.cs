using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class StickyBaseModeTests
{
    [Fact]
    public void Base_mode_stays_selected_while_a_markup_tool_is_active()
    {
        WithHost((window, primary, _) =>
        {
            Click(window, "PanButton");
            WaitForActive(window, "PanButton");
            Assert.Same(Cursors.Hand, primary.Cursor);
            AssertOneBase(window, "PanButton");

            Click(window, "RectangleButton");
            WaitForActive(window, "RectangleButton");
            WaitForActive(window, "PanButton");
            AssertOneBase(window, "PanButton");
            Assert.Same(Cursors.Cross, primary.Cursor);
        });
    }

    [Fact]
    public void Escape_clears_markup_keeps_the_base_mode_and_restores_the_base_cursor()
    {
        WithHost((window, primary, session) =>
        {
            Click(window, "SelectTextButton");
            WaitForActive(window, "SelectTextButton");
            Assert.Same(Cursors.IBeam, primary.Cursor);

            Click(window, "RectangleButton");
            WaitForActive(window, "RectangleButton");
            WaitForActive(window, "SelectTextButton");
            Assert.Same(Cursors.Cross, primary.Cursor);

            primary.Press(ViewPoint(primary, new Point(40, 40)), 1);
            primary.Release(ViewPoint(primary, new Point(40, 40)));
            Assert.True(session.Pages[1].Pending);
            RaiseEscape(window);
            Assert.False(session.Pages[1].Pending);
            WaitForActive(window, "RectangleButton");
            WaitForActive(window, "SelectTextButton");
            Assert.Same(Cursors.Cross, primary.Cursor);

            RaiseEscape(window);
            WaitForActive(window, "SelectTextButton");
            AssertOneBase(window, "SelectTextButton");
            Assert.False(IsActive(window, "RectangleButton"));
            Assert.Same(Cursors.IBeam, primary.Cursor);
            Assert.Null(session.Pages[1].Tool);
        });
    }

    [Fact]
    public void Only_a_base_mode_button_click_changes_the_base_mode()
    {
        WithHost((window, primary, _) =>
        {
            Click(window, "ZoomToolButton");
            WaitForActive(window, "ZoomToolButton");
            AssertOneBase(window, "ZoomToolButton");

            Click(window, "LineButton");
            WaitForActive(window, "LineButton");
            AssertOneBase(window, "ZoomToolButton");

            RaiseEscape(window);
            WaitForActive(window, "ZoomToolButton");
            Assert.False(IsActive(window, "LineButton"));
            AssertOneBase(window, "ZoomToolButton");
            Assert.Same(ZoomTool.Matching(ModifierKeys.None), primary.Cursor);

            Click(window, "NavSelectButton");
            WaitForActive(window, "NavSelectButton");
            AssertOneBase(window, "NavSelectButton");
            Assert.Same(Cursors.Arrow, primary.Cursor);
        });
    }

    [Fact]
    public void Exactly_one_base_mode_is_always_selected()
    {
        WithHost((window, _, _) =>
        {
            AssertOneBase(window, "NavSelectButton");

            Click(window, "PanButton");
            WaitForActive(window, "PanButton");
            AssertOneBase(window, "PanButton");

            Click(window, "SelectTextButton");
            WaitForActive(window, "SelectTextButton");
            AssertOneBase(window, "SelectTextButton");

            Click(window, "ZoomToolButton");
            WaitForActive(window, "ZoomToolButton");
            AssertOneBase(window, "ZoomToolButton");

            Click(window, "HighlightButton");
            WaitForActive(window, "HighlightButton");
            AssertOneBase(window, "ZoomToolButton");

            RaiseEscape(window);
            AssertOneBase(window, "ZoomToolButton");
        });
    }

    [Fact]
    public void Cursor_is_applied_per_pane_on_primary_and_split_secondary()
    {
        WithHost((window, primary, session) =>
        {
            Click(window, "SplitVerticalButton");
            var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
            var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
            ViewerTestHost.Until(() => second.RenderSize.Width > 0 && session.Pages[1].IsRendered);

            Click(window, "PanButton");
            WaitForActive(window, "PanButton");
            ViewerTestHost.Until(() => ReferenceEquals(primary.Cursor, Cursors.Hand) && ReferenceEquals(second.Cursor, Cursors.Hand));
            Assert.Same(Cursors.Hand, primary.Cursor);
            Assert.Same(Cursors.Hand, second.Cursor);

            Click(window, "RectangleButton");
            WaitForActive(window, "RectangleButton");
            WaitForActive(window, "PanButton");
            ViewerTestHost.Until(() => ReferenceEquals(primary.Cursor, Cursors.Cross) && ReferenceEquals(second.Cursor, Cursors.Cross));
            Assert.Same(Cursors.Cross, primary.Cursor);
            Assert.Same(Cursors.Cross, second.Cursor);

            RaiseEscape(window);
            WaitForActive(window, "PanButton");
            ViewerTestHost.Until(() => ReferenceEquals(primary.Cursor, Cursors.Hand) && ReferenceEquals(second.Cursor, Cursors.Hand));
            Assert.Same(Cursors.Hand, primary.Cursor);
            Assert.Same(Cursors.Hand, second.Cursor);
        });
    }

    [Fact]
    public void Opening_a_document_after_idle_does_not_change_the_base_mode()
    {
        WithHost((window, primary, _) =>
        {
            Click(window, "PanButton");
            WaitForActive(window, "PanButton");
            Click(window, "RectangleButton");
            WaitForActive(window, "RectangleButton");
            RaiseEscape(window);
            WaitForActive(window, "PanButton");
            AssertOneBase(window, "PanButton");

            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                PdfDocumentBuilder.Create()
                    .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                    .Save(path);
                var opening = window.OpenDocumentAsync(path);
                ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                opening.GetAwaiter().GetResult();
                var session = Assert.IsType<DocumentSession>(window.Session);
                ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                AssertOneBase(window, "PanButton");
                Assert.Same(Cursors.Hand, primary.Cursor);
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        });
    }

    [Fact]
    public void Non_viewer_regions_keep_the_default_cursor_while_a_special_base_mode_is_active()
    {
        WithHost((window, primary, _) =>
        {
            Click(window, "PanButton");
            WaitForActive(window, "PanButton");
            Assert.Same(Cursors.Hand, primary.Cursor);

            var thumbs = Assert.IsType<Grid>(window.FindName("PageHost"));
            var toolbar = Assert.IsType<Button>(window.FindName("PanButton"));
            var bookmarks = Assert.IsType<Grid>(window.FindName("BookmarkHost"));
            AssertDefaultCursor(thumbs.Cursor);
            AssertDefaultCursor(toolbar.Cursor);
            AssertDefaultCursor(bookmarks.Cursor);
            AssertDefaultCursor(window.Cursor);

            Click(window, "ZoomToolButton");
            WaitForActive(window, "ZoomToolButton");
            Assert.Same(ZoomTool.Matching(ModifierKeys.None), primary.Cursor);
            AssertDefaultCursor(thumbs.Cursor);
            AssertDefaultCursor(toolbar.Cursor);
            AssertOneBase(window, "ZoomToolButton");
        });
    }

    private static void WithHost(Action<SurfaceHostWindow, SurfacePageView, DocumentSession> body)
    {
        var settings = Path.Combine(Path.GetTempPath(), "csi-sticky-" + Guid.NewGuid().ToString("N"), "ui.json");
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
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

    private static void AssertOneBase(SurfaceHostWindow window, string selected)
    {
        var names = new[] { "NavSelectButton", "PanButton", "SelectTextButton", "ZoomToolButton" };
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
    }

    private static void AssertDefaultCursor(Cursor? cursor)
    {
        Assert.True(cursor is null || ReferenceEquals(cursor, Cursors.Arrow));
        Assert.NotSame(Cursors.Hand, cursor);
        Assert.NotSame(Cursors.IBeam, cursor);
        Assert.NotSame(Cursors.Cross, cursor);
    }

    private static Point ViewPoint(SurfacePageView view, Point page)
    {
        var camera = view.Camera();
        return new Point((page.X * camera.Zoom) + camera.PanX, (page.Y * camera.Zoom) + camera.PanY);
    }

    private static void RaiseEscape(Window window)
    {
        var source = PresentationSource.FromVisual(window);
        Assert.NotNull(source);
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Escape)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        };
        window.RaiseEvent(args);
    }
}
