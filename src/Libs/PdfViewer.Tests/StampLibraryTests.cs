using System.IO;
using System.Windows;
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
