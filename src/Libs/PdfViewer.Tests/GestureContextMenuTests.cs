using System.IO;
using System.Windows;
using System.Windows.Controls;
using Common.Core;
using PdfLibrary.Builder;
using Xunit;

namespace PdfViewer.Tests;

public sealed class GestureContextMenuTests
{
    [Fact]
    public void Idle_canvas_shows_cancel_and_finish_disabled()
    {
        WithView((view, surface, _) =>
        {
            Assert.True(view.RightDown(new Point(20, 20)));
            var menu = Assert.IsType<ContextMenu>(view.ContextMenu);
            var cancel = Command(menu, GestureContextMenu.CancelHeader);
            var finish = Command(menu, GestureContextMenu.FinishHeader);
            Assert.False(cancel.IsEnabled);
            Assert.False(finish.IsEnabled);
            cancel.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            finish.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.False(surface.Pending);
            Assert.Empty(surface.Layer.Items);
        });
    }

    [Fact]
    public void Rectangle_gesture_enables_cancel_and_leaves_finish_disabled()
    {
        WithView((view, surface, storePath) =>
        {
            surface.Attach(new RectangleTool(surface.Layer, surface.Overlay, Defaults(storePath, SurfaceToolKind.Rectangle)));
            surface.PointerDown(new Point(40, 40));
            surface.PointerMove(new Point(120, 140));
            Assert.True(surface.Pending);
            Assert.False(surface.CanFinish);
            Assert.True(view.RightDown(new Point(80, 80)));
            var menu = Assert.IsType<ContextMenu>(view.ContextMenu);
            var cancel = Command(menu, GestureContextMenu.CancelHeader);
            var finish = Command(menu, GestureContextMenu.FinishHeader);
            Assert.True(cancel.IsEnabled);
            Assert.False(finish.IsEnabled);
            cancel.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.False(surface.Pending);
            Assert.Empty(surface.Layer.Items);
            Assert.Empty(surface.Overlay.Children);
        });
    }

    [Fact]
    public void Cloud_multi_point_gesture_enables_finish_and_commits_through_page_finish()
    {
        WithView((view, surface, storePath) =>
        {
            surface.Attach(new CloudTool(surface.Layer, surface.Overlay, Defaults(storePath, SurfaceToolKind.Cloud)));
            surface.PointerDown(new Point(40, 40));
            surface.PointerUp(new Point(40, 40));
            surface.PointerDown(new Point(120, 40));
            surface.PointerUp(new Point(120, 40));
            surface.PointerDown(new Point(80, 120));
            surface.PointerUp(new Point(80, 120));
            Assert.True(surface.Pending);
            Assert.True(surface.CanFinish);
            Assert.True(view.RightDown(new Point(80, 80)));
            var menu = Assert.IsType<ContextMenu>(view.ContextMenu);
            var cancel = Command(menu, GestureContextMenu.CancelHeader);
            var finish = Command(menu, GestureContextMenu.FinishHeader);
            Assert.True(cancel.IsEnabled);
            Assert.True(finish.IsEnabled);
            finish.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.False(surface.Pending);
            Assert.IsType<CloudMarkup>(Assert.Single(surface.Layer.Items));
        });
    }

    [Fact]
    public void Cloud_multi_point_cancel_clears_the_pending_gesture()
    {
        WithView((view, surface, storePath) =>
        {
            surface.Attach(new CloudTool(surface.Layer, surface.Overlay, Defaults(storePath, SurfaceToolKind.Cloud)));
            surface.PointerDown(new Point(40, 40));
            surface.PointerUp(new Point(40, 40));
            Assert.True(surface.Pending);
            Assert.True(view.RightDown(new Point(50, 50)));
            var cancel = Command(Assert.IsType<ContextMenu>(view.ContextMenu), GestureContextMenu.CancelHeader);
            Assert.True(cancel.IsEnabled);
            cancel.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.False(surface.Pending);
            Assert.Empty(surface.Layer.Items);
            Assert.Empty(surface.Overlay.Children);
        });
    }

    private static void WithView(Action<SurfacePageView, PageSurface, string> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var view = new SurfacePageView();
                var window = new Window
                {
                    Width = 400,
                    Height = 400,
                    Content = view
                };
                window.Show();
                try
                {
                    view.Show(surface);
                    window.UpdateLayout();
                    body(view, surface, storePath);
                }
                finally
                {
                    window.Content = null;
                    window.Close();
                }
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    private static SurfaceToolDefaults Defaults(string storePath, SurfaceToolKind kind)
    {
        return ViewerTestHost.Await(SurfaceToolDefaults.OpenAsync(new UIPersistence(storePath), kind));
    }

    private static MenuItem Command(ContextMenu menu, string header)
    {
        return Assert.Single(menu.Items.OfType<MenuItem>(), item => Equals(item.Header, header));
    }
}
