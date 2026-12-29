using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ZoomModifierTests
{
    [Fact]
    public void Zoom_cursor_follows_shift_and_ctrl_and_refreshes_on_press_and_release()
    {
        ViewerTestHost.RunSta(() =>
        {
            var view = ShowZoomView(out var window, out _);
            try
            {
                var zoomIn = ZoomTool.Matching(ModifierKeys.None);
                var zoomOut = ZoomTool.Matching(ModifierKeys.Shift);
                Assert.NotSame(zoomIn, zoomOut);
                Assert.Same(zoomOut, ZoomTool.Matching(ModifierKeys.Control));
                Assert.Same(zoomIn, view.Cursor);

                RaiseModifier(window, Key.LeftShift, down: true);
                Assert.Same(zoomOut, view.Cursor);

                RaiseModifier(window, Key.LeftShift, down: false);
                Assert.Same(zoomIn, view.Cursor);

                RaiseModifier(window, Key.LeftCtrl, down: true);
                Assert.Same(zoomOut, view.Cursor);

                RaiseModifier(window, Key.LeftCtrl, down: false);
                Assert.Same(zoomIn, view.Cursor);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Click_zooms_in_with_no_modifier_and_out_with_shift_or_ctrl()
    {
        ViewerTestHost.RunSta(() =>
        {
            var view = ShowZoomView(out var window, out _);
            try
            {
                var point = new Point(40, 30);
                Assert.Equal(1, view.Zoom());

                view.Press(point, 1);
                view.Release(point);
                Assert.Equal(SurfacePageView.WheelZoom(120), view.Zoom());

                RaiseModifier(window, Key.LeftShift, down: true);
                view.Press(point, 1);
                view.Release(point);
                Assert.Equal(1, view.Zoom());
                RaiseModifier(window, Key.LeftShift, down: false);

                view.Press(point, 1);
                view.Release(point);
                Assert.Equal(SurfacePageView.WheelZoom(120), view.Zoom());

                RaiseModifier(window, Key.LeftCtrl, down: true);
                view.Press(point, 1);
                view.Release(point);
                Assert.Equal(1, view.Zoom());
                RaiseModifier(window, Key.LeftCtrl, down: false);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Drag_still_fits_the_marquee_rect()
    {
        ViewerTestHost.RunSta(() =>
        {
            var surface = new PageSurface();
            var view = new SurfacePageView();
            view.SetZoomTool(true);
            view.Show(surface);
            view.Measure(new Size(200, 100));
            view.Arrange(new Rect(0, 0, 200, 100));
            view.Press(new Point(20, 10), 1);
            view.Move(new Point(120, 60));
            view.Release(new Point(120, 60));
            var camera = view.Camera();
            Assert.Equal(2, camera.Zoom);
            Assert.Equal(-40, camera.PanX);
            Assert.Equal(-20, camera.PanY);
        });
    }

    [Fact]
    public void Cursor_still_refreshes_after_unload_and_reload()
    {
        ViewerTestHost.RunSta(() =>
        {
            var view = ShowZoomView(out var window, out var root);
            try
            {
                var zoomIn = ZoomTool.Matching(ModifierKeys.None);
                var zoomOut = ZoomTool.Matching(ModifierKeys.Shift);
                RaiseModifier(window, Key.LeftShift, down: true);
                Assert.Same(zoomOut, view.Cursor);
                RaiseModifier(window, Key.LeftShift, down: false);
                Assert.Same(zoomIn, view.Cursor);

                root.Children.Remove(view);
                window.UpdateLayout();
                root.Children.Add(view);
                window.UpdateLayout();
                view.Show(new PageSurface());
                view.SetZoomTool(true);
                view.Measure(new Size(200, 100));
                view.Arrange(new Rect(0, 0, 200, 100));

                RaiseModifier(window, Key.LeftShift, down: true);
                Assert.Same(zoomOut, view.Cursor);
                RaiseModifier(window, Key.LeftShift, down: false);
                Assert.Same(zoomIn, view.Cursor);

                RaiseModifier(window, Key.LeftCtrl, down: true);
                Assert.Same(zoomOut, view.Cursor);
                RaiseModifier(window, Key.LeftCtrl, down: false);
                Assert.Same(zoomIn, view.Cursor);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static SurfacePageView ShowZoomView(out Window window, out Grid root)
    {
        var view = new SurfacePageView();
        root = new Grid();
        root.Children.Add(view);
        window = new Window
        {
            Width = 240,
            Height = 180,
            Content = root,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.None,
            ShowActivated = true
        };
        window.Show();
        window.UpdateLayout();
        view.Measure(new Size(200, 100));
        view.Arrange(new Rect(0, 0, 200, 100));
        view.Show(new PageSurface());
        view.SetZoomTool(true);
        view.Focus();
        return view;
    }

    private static void RaiseModifier(Window window, Key key, bool down)
    {
        var source = PresentationSource.FromVisual(window)
            ?? throw new InvalidOperationException("The window has no presentation source.");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
        {
            RoutedEvent = down ? Keyboard.PreviewKeyDownEvent : Keyboard.PreviewKeyUpEvent
        };
        window.RaiseEvent(args);
    }
}
