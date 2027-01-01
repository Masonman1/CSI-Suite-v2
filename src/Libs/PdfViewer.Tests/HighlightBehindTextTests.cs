using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class HighlightBehindTextTests
{
    [Fact]
    public void Single_page_highlight_keeps_page_text_readable()
    {
        WithHost((window, session, view) =>
        {
            PlaceHighlight(window, session, view);
            var surface = session.Pages[1];
            Assert.False(surface.IsBitmap);
            Assert.True(surface.IsRendered);
            Assert.NotEmpty(surface.Highlights.Children);
            window.UpdateLayout();
            var hello = Assert.Single(ViewerTestHost.Await(session.FragmentsAsync(1)));
            var ink = view.TransformToAncestor(window).TransformBounds(ViewInk(view, GlyphInk(surface.Content, hello)));
            var bitmap = Snapshot(window);
            var glyph = Darkest(bitmap, ink);
            Assert.True(glyph.R < 40 && glyph.G < 40 && glyph.B < 40, $"single-page highlight covered glyph pixel {glyph}");
        });
    }

    [Fact]
    public void Continuous_highlight_keeps_page_text_readable()
    {
        WithHost((window, session, view) =>
        {
            Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ViewerTestHost.Until(() => view.Visibility == Visibility.Collapsed, 10000);
            var pane = Assert.IsType<Grid>(window.FindName("PrimaryPane"));
            ViewerTestHost.Until(() => ContinuousPaneView.FindVisual(pane, 1) is ContinuousPageVisual shown && shown.Surface is { IsRendered: true }, 10000);

            Assert.IsType<Button>(window.FindName("HighlightButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ViewerTestHost.Until(() => session.Pages[1].Tool is HighlightTool, 10000);

            var hello = Assert.Single(ViewerTestHost.Await(session.FragmentsAsync(1)));
            var surface = session.Pages[1];
            surface.PointerDown(new Point(hello.Bounds.Left, MidY(hello.Bounds)));
            surface.PointerMove(new Point(hello.Bounds.Right, MidY(hello.Bounds)));
            surface.PointerUp(new Point(hello.Bounds.Right, MidY(hello.Bounds)));
            Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
            ViewerTestHost.Until(() =>
            {
                if (!surface.IsRendered || surface.IsBitmap || surface.Highlights.Children.Count == 0)
                {
                    return false;
                }

                window.UpdateLayout();
                var shown = ContinuousPaneView.FindVisual(pane, 1);
                if (shown?.Surface is null)
                {
                    return false;
                }

                var sample = shown.TransformToAncestor(window).TransformBounds(ScaleInk(GlyphInk(surface.Content, hello), shown, session.PageSize(1)));
                var pixel = Darkest(Snapshot(window), sample);
                return pixel.R < 40 && pixel.G < 40 && pixel.B < 40;
            }, 10000);

            var visual = ContinuousPaneView.FindVisual(pane, 1);
            Assert.NotNull(visual);
            Assert.NotNull(visual.Surface);
            Assert.False(visual.Surface.IsBitmap);
            var ink = visual.TransformToAncestor(window).TransformBounds(ScaleInk(GlyphInk(surface.Content, hello), visual, session.PageSize(1)));
            var bitmap = Snapshot(window);
            var glyph = Darkest(bitmap, ink);
            Assert.True(glyph.R < 40 && glyph.G < 40 && glyph.B < 40, $"continuous highlight covered glyph pixel {glyph}");
        });
    }

    private static void WithHost(Action<SurfaceHostWindow, DocumentSession, SurfacePageView> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-highlight-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session is DocumentSession opened && opened.Pages.ContainsKey(1) && opened.Pages[1].IsRendered, 10000);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0);
                    body(window, window.Session!, view);
                }
                finally
                {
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
        }
    }

    private static void PlaceHighlight(SurfaceHostWindow window, DocumentSession session, SurfacePageView view)
    {
        Assert.IsType<Button>(window.FindName("HighlightButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ViewerTestHost.Until(() => session.FragmentReads > 0 && session.Pages[1].Tool is HighlightTool, 10000);
        var hello = Assert.Single(ViewerTestHost.Await(session.FragmentsAsync(1)));
        var start = ToView(view, new Point(hello.Bounds.Left, MidY(hello.Bounds)));
        var end = ToView(view, new Point(hello.Bounds.Right, MidY(hello.Bounds)));
        ViewerTestHost.Until(() =>
        {
            if (session.Pages[1].Pending)
            {
                return true;
            }

            view.Press(start, 1);
            return session.Pages[1].Pending;
        });
        view.Move(end);
        view.Release(end);
        Assert.IsType<HighlightMarkup>(Assert.Single(session.Pages[1].Layer.Items));
    }

    private static double MidY(Rect bounds) => bounds.Top + (bounds.Height / 2);

    private static Point ToView(SurfacePageView view, Point page)
    {
        var camera = view.Camera();
        return new Point((page.X * camera.Zoom) + camera.PanX, (page.Y * camera.Zoom) + camera.PanY);
    }

    private static Rect ViewInk(SurfacePageView view, Rect ink)
    {
        var camera = view.Camera();
        return new Rect((ink.X * camera.Zoom) + camera.PanX, (ink.Y * camera.Zoom) + camera.PanY, ink.Width * camera.Zoom, ink.Height * camera.Zoom);
    }

    private static Rect ScaleInk(Rect ink, ContinuousPageVisual visual, Size page)
    {
        var zoom = page.Width > 0 ? visual.RenderSize.Width / page.Width : 1;
        return new Rect(ink.X * zoom, ink.Y * zoom, ink.Width * zoom, ink.Height * zoom);
    }

    private static Rect GlyphInk(Drawing content, PageFragment fragment)
    {
        var ink = Rect.Empty;
        Walk(content, Transform.Identity, fragment, ref ink);
        Assert.False(ink.IsEmpty);
        return ink;
    }

    private static void Walk(Drawing drawing, Transform transform, PageFragment fragment, ref Rect ink)
    {
        if (drawing is DrawingGroup group)
        {
            var next = group.Transform is null || group.Transform.Value.IsIdentity
                ? transform
                : Multiply(group.Transform, transform);
            foreach (var child in group.Children)
            {
                Walk(child, next, fragment, ref ink);
            }

            return;
        }

        if (drawing is not GeometryDrawing && drawing is not GlyphRunDrawing)
        {
            return;
        }

        var bounds = drawing.Bounds.IsEmpty ? Rect.Empty : transform.TransformBounds(drawing.Bounds);
        var area = fragment.Bounds;
        if (bounds.IsEmpty || bounds.Height <= 0 || bounds.Width <= 0 || area.IsEmpty)
        {
            return;
        }

        if (bounds.Height > area.Height * 2 || bounds.Right <= area.Left || bounds.Left >= area.Right)
        {
            return;
        }

        var center = bounds.Top + (bounds.Height / 2);
        if (center < area.Top || center > area.Bottom)
        {
            return;
        }

        ink = ink.IsEmpty ? bounds : Rect.Union(ink, bounds);
    }

    private static Transform Multiply(Transform local, Transform parent)
    {
        if (parent.Value.IsIdentity)
        {
            return local;
        }

        var group = new TransformGroup();
        group.Children.Add(local);
        group.Children.Add(parent);
        return group;
    }

    private static RenderTargetBitmap Snapshot(Window window)
    {
        var width = Math.Max(1, (int)Math.Ceiling(window.ActualWidth));
        var height = Math.Max(1, (int)Math.Ceiling(window.ActualHeight));
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        return bitmap;
    }

    private static Color Darkest(RenderTargetBitmap bitmap, Rect area)
    {
        var darkest = Colors.White;
        var score = int.MaxValue;
        var x0 = Math.Max(0, (int)Math.Floor(area.Left));
        var y0 = Math.Max(0, (int)Math.Floor(area.Top));
        var x1 = Math.Min(bitmap.PixelWidth - 1, (int)Math.Ceiling(area.Right));
        var y1 = Math.Min(bitmap.PixelHeight - 1, (int)Math.Ceiling(area.Bottom));
        var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
        bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                var i = ((y * bitmap.PixelWidth) + x) * 4;
                var color = Color.FromRgb(pixels[i + 2], pixels[i + 1], pixels[i]);
                var sum = color.R + color.G + color.B;
                if (sum < score)
                {
                    score = sum;
                    darkest = color;
                }
            }
        }

        return darkest;
    }
}
