using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using PDFiumCore;
using Xunit;

namespace PdfViewer.Tests;

public sealed class StampLibraryTests
{
    [Fact]
    public void Adding_a_pdf_makes_it_appear_in_the_library()
    {
        ViewerTestHost.Run(() =>
        {
            var directory = NewDirectory();
            try
            {
                var pdf = Page();
                var library = new StampLibrary(directory);
                var added = library.Add("Seal", pdf);

                Assert.Equal("Seal", added.Name);
                Assert.Equal(pdf, added.Pdf);
                var listed = Assert.Single(library.Load());
                Assert.Equal(added.Id, listed.Id);
                Assert.Equal("Seal", listed.Name);
                Assert.Equal(pdf, listed.Pdf);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        });
    }

    [Fact]
    public void Adding_a_png_converts_it_to_a_pdf_and_lists_it()
    {
        ViewerTestHost.Run(() =>
        {
            var directory = NewDirectory();
            try
            {
                var library = new StampLibrary(directory);
                var added = library.Add("Mark", TransparentPng());

                Assert.Equal("Mark", added.Name);
                Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(added.Pdf.AsSpan(0, 4)), StringComparison.Ordinal);
                using (var document = PdfMemDocument.Open(added.Pdf))
                {
                    Assert.Equal(1, fpdfview.FPDF_GetPageCount(document.Handle));
                }

                var pixels = Render(added.Pdf);
                Assert.Contains(pixels, pixel => pixel.A == 0);
                Assert.Contains(pixels, pixel => pixel.A == 255 && pixel.R > 200 && pixel.G < 20 && pixel.B < 20);
                var listed = Assert.Single(library.Load());
                Assert.Equal(added.Pdf, listed.Pdf);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        });
    }

    [Fact]
    public void The_library_survives_a_reload()
    {
        ViewerTestHost.Run(() =>
        {
            var directory = NewDirectory();
            try
            {
                var pdf = Page();
                var first = new StampLibrary(directory);
                first.Add("Seal", pdf);
                var png = first.Add("Mark", TransparentPng());

                var reloaded = new StampLibrary(directory).Load();
                Assert.Equal(2, reloaded.Count);
                Assert.Equal("Seal", reloaded[0].Name);
                Assert.Equal(pdf, reloaded[0].Pdf);
                Assert.Equal("Mark", reloaded[1].Name);
                Assert.Equal(png.Pdf, reloaded[1].Pdf);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        });
    }

    [Fact]
    public void Placing_a_stamp_creates_a_markup_that_moves_resizes_and_deletes()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            var pdf = Page();
            control.BeginPdfStamp(pdf);
            var click = new Point(48, 48);
            ViewerTestHost.Drag(window, control.PageImage, click, click);

            var placed = Assert.Single(control.StampsOn(1));
            Assert.Null(placed.Kind);
            Assert.Null(placed.Image);
            Assert.Equal(pdf, placed.Pdf);
            Assert.NotNull(placed.Drawing);
            Assert.Equal(StampMarkup.DefaultScale, placed.Scale);
            Assert.Empty(control.MarkupsOn(1));

            var bounds = StampMarkupLayout.Bounds(placed);
            var center = new Point(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
            MarkupEditTests.AssertNear(center, click);
            ViewerTestHost.RaiseKey(control, Key.Escape);
            ViewerTestHost.Drag(window, control.PageImage, center, center);
            Assert.Single(control.SelectedStamps);

            ViewerTestHost.Drag(window, control.PageImage, center, new Point(center.X + 12, center.Y + 8));
            var moved = Assert.Single(control.StampsOn(1));
            MarkupEditTests.AssertNear(moved.Position, new Point(placed.Position.X + 12, placed.Position.Y + 8));
            Assert.Equal(pdf, moved.Pdf);

            var before = StampMarkupLayout.Bounds(moved);
            ViewerTestHost.Drag(window, control.PageImage, before.BottomRight, new Point(before.Right + 10, before.Bottom + 6));
            var resized = Assert.Single(control.StampsOn(1));
            var after = StampMarkupLayout.Bounds(resized);
            Assert.True(Math.Abs(after.Width - (before.Width + 10)) < 2, $"width {before.Width} -> {after.Width}");
            Assert.True(Math.Abs(after.Height - (before.Height + 6)) < 2, $"height {before.Height} -> {after.Height}");
            MarkupEditTests.AssertNear(after.TopLeft, before.TopLeft);

            ViewerTestHost.RaiseKey(control, Key.Delete);
            Assert.Empty(control.StampsOn(1));
            Assert.Empty(control.SelectedStamps);
        });
    }

    [Fact]
    public void A_letter_signature_hugs_the_ink_and_centers_under_the_click()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            const double inkWidth = 36;
            const double inkHeight = 12;
            var pdf = PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(612, 792), page => page.AddRectangle(288, 390, inkWidth, inkHeight, PdfColor.FromRgb(1, 0, 0), null, 0))
                .ToByteArray();
            control.BeginPdfStamp(pdf);
            var click = new Point(48, 48);
            ViewerTestHost.Drag(window, control.PageImage, click, click);

            var placed = Assert.Single(control.StampsOn(1));
            var bounds = StampMarkupLayout.Bounds(placed);
            var fraction = OverlayResources.Get<double>(OverlayResources.StampPadFractionKey);
            var inches = OverlayResources.Get<double>(OverlayResources.StampPadInchesKey) * PdfUnits.DipPerInch;
            var padX = Math.Max(PdfUnits.ToDips(inkWidth) * fraction, inches);
            var padY = Math.Max(PdfUnits.ToDips(inkHeight) * fraction, inches);
            var expectedWidth = PdfUnits.ToDips(inkWidth) + (padX * 2);
            var expectedHeight = PdfUnits.ToDips(inkHeight) + (padY * 2);
            Assert.True(Math.Abs(bounds.Width - expectedWidth) < 6, $"width {bounds.Width} expected {expectedWidth}");
            Assert.True(Math.Abs(bounds.Height - expectedHeight) < 6, $"height {bounds.Height} expected {expectedHeight}");
            Assert.True(bounds.Width < PdfUnits.ToDips(612) / 2, $"width {bounds.Width} is the page");
            Assert.InRange(placed.Drawing!.Width, bounds.Width - 1, bounds.Width + 1);

            var center = new Point(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
            MarkupEditTests.AssertNear(center, click);
            Assert.True(StampMarkupLayout.Hits(placed, center));
            Assert.False(StampMarkupLayout.Hits(placed, new Point(bounds.Left - 2, center.Y)));

            var source = Assert.IsAssignableFrom<DrawingImage>(control.PageImage.Source);
            var page = new Rect(new Size(source.Width, source.Height));
            var grip = OverlayResources.Get<double>(OverlayResources.HandleSizeKey);
            MarkupSession.VisitHandles(StampMarkupLayout.BoundsMarkup(placed), (_, point) =>
            {
                var left = point.X - (grip / 2);
                var top = point.Y - (grip / 2);
                Assert.True(
                    left >= page.Left && top >= page.Top && left + grip <= page.Right && top + grip <= page.Bottom,
                    $"grip at {point} leaves {page.Width}x{page.Height}");
            });
        });
    }

    [Fact]
    public void An_opaque_page_keeps_the_full_page_size()
    {
        ViewerTestHost.Run(() =>
        {
            var pdf = PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(72, 72), page => page.AddRectangle(0, 0, 72, 72, PdfColor.FromRgb(1, 1, 1), null, 0))
                .ToByteArray();
            var appearance = StampAppearance.Read(pdf);
            Assert.InRange(appearance.Size.Width, PdfUnits.ToDips(72) - 1, PdfUnits.ToDips(72) + 1);
            Assert.InRange(appearance.Size.Height, PdfUnits.ToDips(72) - 1, PdfUnits.ToDips(72) + 1);
        });
    }

    [Fact]
    public void Tiny_ink_is_at_least_the_grip_minimum()
    {
        ViewerTestHost.Run(() =>
        {
            var pdf = PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(612, 792), page => page.AddRectangle(300, 400, 1, 1, PdfColor.FromRgb(0, 0, 0), null, 0))
                .ToByteArray();
            var appearance = StampAppearance.Read(pdf);
            var minimum = OverlayResources.Get<double>(OverlayResources.HandleSizeKey) * 2;
            Assert.True(appearance.Size.Width >= minimum, $"width {appearance.Size.Width}");
            Assert.True(appearance.Size.Height >= minimum, $"height {appearance.Size.Height}");
            Assert.True(appearance.Size.Width < 80 && appearance.Size.Height < 80, $"{appearance.Size.Width}x{appearance.Size.Height}");
        });
    }

    private static string NewDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "csi-stamps-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static byte[] Page()
    {
        return PdfDocumentBuilder.Create()
            .AddPage(new PdfSize(36, 18), page => page.AddRectangle(1, 1, 8, 8, PdfColor.FromRgb(1, 0, 0), null, 0))
            .ToByteArray();
    }

    private static byte[] TransparentPng()
    {
        var pixels = new byte[]
        {
            0, 0, 0, 0,
            0, 0, 255, 255,
            0, 255, 0, 255,
            255, 0, 0, 128
        };
        var source = BitmapSource.Create(2, 2, PdfUnits.DipPerInch, PdfUnits.DipPerInch, PixelFormats.Bgra32, null, pixels, 8);
        source.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static List<(byte B, byte G, byte R, byte A)> Render(byte[] pdf)
    {
        var path = Path.Combine(Path.GetTempPath(), "csi-stamp-render-" + Guid.NewGuid().ToString("N") + ".pdf");
        File.WriteAllBytes(path, pdf);
        try
        {
            using var page = new VectorPage();
            page.Open(path);
            if (!page.TryPage(1, out var image, out var size))
            {
                throw new InvalidDataException("Stamp PDF has no page.");
            }

            var visual = new System.Windows.Media.DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawImage(image, new Rect(size));
            }

            var width = Math.Max(1, (int)Math.Round(size.Width));
            var height = Math.Max(1, (int)Math.Round(size.Height));
            var bitmap = new RenderTargetBitmap(width, height, PdfUnits.DipPerInch, PdfUnits.DipPerInch, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var bytes = new byte[width * height * 4];
            bitmap.CopyPixels(bytes, width * 4, 0);
            var pixels = new List<(byte B, byte G, byte R, byte A)>(width * height);
            for (var index = 0; index < bytes.Length; index += 4)
            {
                pixels.Add((bytes[index], bytes[index + 1], bytes[index + 2], bytes[index + 3]));
            }

            return pixels;
        }
        finally
        {
            File.Delete(path);
        }
    }
}
