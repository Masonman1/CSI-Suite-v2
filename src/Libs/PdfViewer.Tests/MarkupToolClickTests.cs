using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupToolClickTests
{
    [Fact]
    public void Rectangle_tool_click_on_existing_markup_starts_the_gesture()
    {
        WithPage((surface, storePath) =>
        {
            var existing = PlaceRectangle(surface, new Point(40, 50), new Point(140, 180));
            var bounds = existing.Bounds;
            surface.Attach(new RectangleTool(surface.Layer, surface.Overlay, Defaults(storePath, SurfaceToolKind.Rectangle)));

            var onExisting = new Point(90, 110);
            Assert.Same(existing, surface.Layer.HitTest(onExisting));
            surface.PointerDown(onExisting);
            Assert.Null(surface.Selected);
            Assert.True(surface.Pending);
            Assert.Equal(bounds, existing.Bounds);
            Assert.Single(surface.Layer.Items);

            surface.PointerMove(new Point(120, 150));
            Assert.NotEmpty(surface.Overlay.Children);
            Assert.Equal(bounds, existing.Bounds);
            surface.PointerUp(new Point(160, 200));
            Assert.Equal(2, surface.Layer.Items.Count);
            Assert.Equal(bounds, existing.Bounds);
            Assert.IsType<RectangleMarkup>(surface.Layer.Items[1]);
        });
    }

    [Fact]
    public void Line_tool_click_on_existing_markup_starts_the_gesture()
    {
        WithPage((surface, storePath) =>
        {
            var existing = PlaceLine(surface, new Point(40, 40), new Point(160, 140));
            var start = existing.Start;
            var end = existing.End;
            surface.Attach(new LineTool(surface.Layer, surface.Overlay, Defaults(storePath, SurfaceToolKind.Line)));

            var onExisting = new Point(100, 90);
            Assert.Same(existing, surface.Layer.HitTest(onExisting));
            surface.PointerDown(onExisting);
            Assert.Null(surface.Selected);
            Assert.True(surface.Pending);
            Assert.Equal(start, existing.Start);
            Assert.Equal(end, existing.End);

            surface.PointerMove(new Point(180, 160));
            Assert.NotEmpty(surface.Overlay.Children);
            surface.PointerUp(new Point(200, 180));
            Assert.Equal(2, surface.Layer.Items.Count);
            Assert.Equal(start, existing.Start);
            Assert.Equal(end, existing.End);
            Assert.IsType<LineMarkup>(surface.Layer.Items[1]);
        });
    }

    [Fact]
    public void Text_tool_click_on_existing_markup_starts_the_gesture()
    {
        WithPage((surface, storePath) =>
        {
            var existing = PlaceTextBox(surface, new Point(40, 50), new Point(180, 140));
            var bounds = existing.Bounds;
            surface.Attach(new TextBoxTool(surface.Layer, surface.Overlay, Defaults(storePath, SurfaceToolKind.TextBox)));

            var onExisting = new Point(80, 90);
            Assert.Same(existing, surface.Layer.HitTest(onExisting));
            surface.PointerDown(onExisting);
            Assert.Null(surface.Selected);
            Assert.False(surface.IsEditing);
            Assert.True(surface.Pending);
            Assert.Equal(bounds, existing.Bounds);

            surface.PointerMove(new Point(120, 120));
            Assert.NotEmpty(surface.Overlay.Children);
            surface.PointerUp(new Point(220, 200));
            Assert.Equal(2, surface.Layer.Items.Count);
            Assert.Equal(bounds, existing.Bounds);
            Assert.IsType<TextBoxMarkup>(surface.Layer.Items[1]);
        });
    }

    [Fact]
    public void Stamp_tool_click_on_existing_markup_places_a_stamp()
    {
        var directory = Path.Combine(Path.GetTempPath(), "csi-markup-click-" + Guid.NewGuid().ToString("N"));
        try
        {
            WithPage((surface, _) =>
            {
                var library = new StampLibrary(directory);
                var source = StampSource.Import(library, "Mark", StampPng());
                var existing = source.Place(new Point(160, 140));
                surface.Layer.Add(existing);
                surface.Layer.Rebuild();
                var bounds = existing.Bounds;
                surface.Attach(new StampTool(surface.Layer, surface.Overlay, source));

                var onExisting = new Point(160, 140);
                Assert.Same(existing, surface.Layer.HitTest(onExisting));
                surface.PointerDown(onExisting);
                Assert.Null(surface.Selected);
                Assert.Equal(bounds, existing.Bounds);
                surface.PointerUp(onExisting);
                Assert.Equal(2, surface.Layer.Items.Count);
                Assert.Equal(bounds, existing.Bounds);
                Assert.IsType<PdfViewer.Surface.StampMarkup>(surface.Layer.Items[1]);
            });
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [Fact]
    public void Highlight_tool_click_on_existing_markup_starts_the_gesture()
    {
        WithTextPage((surface, storePath, fragments) =>
        {
            var hello = fragments[0];
            var existing = new HighlightMarkup([hello.LineBox], Colors.Yellow, 0.4);
            surface.Layer.Add(existing);
            surface.Layer.Rebuild();
            var bands = existing.Bands.ToArray();
            surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, Defaults(storePath, SurfaceToolKind.Highlight), fragments));

            var onExisting = Center(hello.Bounds);
            Assert.Same(existing, surface.Layer.HitTest(onExisting));
            surface.PointerDown(onExisting);
            Assert.Null(surface.Selected);
            Assert.True(surface.Pending);
            Assert.Equal(bands, existing.Bands);

            var world = fragments[1];
            var highlightEnd = new Point(Center(world.Bounds).X, Center(world.Bounds).Y + 4);
            surface.PointerMove(highlightEnd);
            Assert.NotEmpty(surface.BandPreview.Children);
            surface.PointerUp(highlightEnd);
            Assert.Equal(2, surface.Layer.Items.Count);
            Assert.Equal(bands, existing.Bands);
            Assert.IsType<HighlightMarkup>(surface.Layer.Items[1]);
        });
    }

    [Fact]
    public void Strike_through_tool_click_on_existing_markup_starts_the_gesture()
    {
        WithTextPage((surface, storePath, fragments) =>
        {
            var hello = fragments[0];
            var existing = new StrikeThroughMarkup([hello.LineBox], new SurfaceStroke(Colors.Red, SurfaceStroke.FallbackThickness));
            surface.Layer.Add(existing);
            surface.Layer.Rebuild();
            var bands = existing.Bands.ToArray();
            surface.Attach(new StrikeThroughTool(surface.Layer, surface.Overlay, Defaults(storePath, SurfaceToolKind.StrikeThrough), fragments));

            var onExisting = Center(hello.Bounds);
            Assert.Same(existing, surface.Layer.HitTest(onExisting));
            surface.PointerDown(onExisting);
            Assert.Null(surface.Selected);
            Assert.True(surface.Pending);
            Assert.Equal(bands, existing.Bands);

            var world = fragments[1];
            var strikeEnd = new Point(Center(world.Bounds).X, Center(world.Bounds).Y + 4);
            surface.PointerMove(strikeEnd);
            Assert.NotEmpty(surface.Overlay.Children);
            surface.PointerUp(strikeEnd);
            Assert.Equal(2, surface.Layer.Items.Count);
            Assert.Equal(bands, existing.Bands);
            Assert.IsType<StrikeThroughMarkup>(surface.Layer.Items[1]);
        });
    }

    [Fact]
    public void Arrow_tool_click_on_existing_markup_starts_the_gesture()
    {
        WithPage((surface, storePath) =>
        {
            var existing = PlaceRectangle(surface, new Point(40, 50), new Point(140, 180));
            var bounds = existing.Bounds;
            surface.Attach(new ArrowTool(surface.Layer, surface.Overlay, Defaults(storePath, SurfaceToolKind.Arrow)));

            surface.PointerDown(new Point(90, 110));
            Assert.Null(surface.Selected);
            Assert.True(surface.Pending);
            Assert.Equal(bounds, existing.Bounds);
            surface.PointerUp(new Point(200, 80));
            Assert.Equal(2, surface.Layer.Items.Count);
            Assert.Equal(bounds, existing.Bounds);
            Assert.IsType<ArrowMarkup>(surface.Layer.Items[1]);
        });
    }

    [Fact]
    public void Select_tool_click_selects_existing_markup()
    {
        WithPage((surface, _) =>
        {
            var existing = PlaceRectangle(surface, new Point(40, 50), new Point(140, 180));
            surface.Attach(new SurfacePointerTool());
            surface.PointerDown(new Point(90, 110));
            Assert.Same(existing, surface.Selected);
            Assert.NotEmpty(surface.Adorners.Children);
            Assert.Single(surface.Layer.Items);
        });
    }

    [Fact]
    public void Idle_click_selects_existing_markup()
    {
        WithPage((surface, _) =>
        {
            var existing = PlaceRectangle(surface, new Point(40, 50), new Point(140, 180));
            surface.Stop();
            surface.PointerDown(new Point(90, 110));
            Assert.Same(existing, surface.Selected);
            Assert.NotEmpty(surface.Adorners.Children);
            Assert.Single(surface.Layer.Items);
        });
    }

    [Fact]
    public void Draw_tool_empty_page_click_still_starts_the_gesture()
    {
        WithPage((surface, storePath) =>
        {
            PlaceRectangle(surface, new Point(40, 50), new Point(140, 180));
            surface.Attach(new RectangleTool(surface.Layer, surface.Overlay, Defaults(storePath, SurfaceToolKind.Rectangle)));

            var empty = new Point(8, 8);
            Assert.Null(surface.Layer.HitTest(empty));
            surface.PointerDown(empty);
            Assert.Null(surface.Selected);
            Assert.True(surface.Pending);
            surface.PointerUp(empty);
            Assert.True(surface.Pending);
            surface.PointerDown(new Point(30, 30));
            surface.PointerUp(new Point(30, 30));
            Assert.Equal(2, surface.Layer.Items.Count);
        });
    }

    private static void WithPage(Action<PageSurface, string> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-markup-click-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                body(session.Pages[1], storePath);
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

    private static void WithTextPage(Action<PageSurface, string, IReadOnlyList<PageFragment>> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-markup-click-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Hello", 72, 520, "Helvetica", 12);
                    page.AddText("World", 160, 520, "Helvetica", 12);
                })
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                body(session.Page(1), storePath, fragments);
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

    private static RectangleMarkup PlaceRectangle(PageSurface surface, Point start, Point end)
    {
        var markup = new RectangleMarkup(start, end, new SurfaceStroke(SurfaceStroke.FallbackColor, SurfaceStroke.FallbackThickness));
        surface.Layer.Add(markup);
        surface.Layer.Rebuild();
        return markup;
    }

    private static LineMarkup PlaceLine(PageSurface surface, Point start, Point end)
    {
        var markup = new LineMarkup(start, end, new SurfaceStroke(SurfaceStroke.FallbackColor, SurfaceStroke.FallbackThickness));
        surface.Layer.Add(markup);
        surface.Layer.Rebuild();
        return markup;
    }

    private static TextBoxMarkup PlaceTextBox(PageSurface surface, Point start, Point end)
    {
        var markup = new TextBoxMarkup(start, end, new SurfaceText(SurfaceText.FallbackFamily, SurfaceText.FallbackSize, SurfaceText.FallbackColor));
        markup.Commit("Note");
        surface.Layer.Add(markup);
        surface.Layer.Rebuild();
        return markup;
    }

    private static Point Center(Rect bounds)
    {
        return new Point(bounds.Left + (bounds.Width / 2d), bounds.Top + (bounds.Height / 2d));
    }

    private static byte[] StampPng()
    {
        const int size = 32;
        var pixels = new byte[size * size * 4];
        for (var index = 0; index < pixels.Length; index += 4)
        {
            pixels[index + 1] = 180;
            pixels[index + 3] = 255;
        }

        var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        bitmap.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }
}
