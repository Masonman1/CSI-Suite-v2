using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Threading;
using PDFiumCore;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PdfExtractTests
{
    private const float WidthTolerance = 0.01f;

    private static string SamplePath => Path.Combine(AppContext.BaseDirectory, "sample.pdf");

    [Fact]
    public void ExtractPages_returns_the_requested_pages_in_order()
    {
        UsePdf(BuildSizedPdf(), (control, path) =>
        {
            var before = File.ReadAllBytes(path);
            control.CurrentPage = 2;
            control.Zoom = 2;
            control.RenameBookmark(control.Bookmarks[0], "Renamed");

            AssertWidths(control.ExtractPages(3, 1), 216, 72);
            AssertWidths(control.ExtractPages(2, 1, 2), 144, 72, 144);
            Assert.Equal(before, File.ReadAllBytes(path));
            Assert.Equal(3, control.PageCount);
            Assert.Equal(2, control.CurrentPage);
            Assert.Equal(2d, control.Zoom);
            Assert.Equal("Renamed", control.Bookmarks[0].Title);
        });
    }

    [Fact]
    public void ExtractPages_writes_the_requested_pages_to_a_path()
    {
        UsePdf(BuildSizedPdf(), (control, path) =>
        {
            var before = File.ReadAllBytes(path);
            control.CurrentPage = 3;
            control.Zoom = 1.5;
            var output = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
            try
            {
                control.ExtractPages(output, 3, 1);
                AssertWidths(File.ReadAllBytes(output), 216, 72);
                Assert.Equal(before, File.ReadAllBytes(path));
                Assert.Equal(3, control.PageCount);
                Assert.Equal(3, control.CurrentPage);
                Assert.Equal(1.5d, control.Zoom);
                Assert.Equal("Chapter", control.Bookmarks[0].Title);
            }
            finally
            {
                if (File.Exists(output))
                {
                    File.Delete(output);
                }
            }
        });
    }

    [Fact]
    public void ExtractPages_rejects_missing_pages_and_a_closed_viewer()
    {
        RunSta(() =>
        {
            using var control = new PdfViewerControl();
            Assert.Throws<InvalidOperationException>(() => control.ExtractPages(1));
            Assert.Throws<ArgumentNullException>(() => control.ExtractPages((string)null!));

            control.Load(SamplePath);
            Assert.Throws<ArgumentException>(() => control.ExtractPages());
            Assert.Throws<ArgumentNullException>(() => control.ExtractPages((int[])null!));
            Assert.Throws<ArgumentOutOfRangeException>(() => control.ExtractPages(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => control.ExtractPages(control.PageCount + 1));
            Assert.Throws<ArgumentException>(() => control.ExtractPages(" "));

            var output = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
            try
            {
                Assert.Throws<ArgumentException>(() => control.ExtractPages(output));
                Assert.Throws<ArgumentOutOfRangeException>(() => control.ExtractPages(output, 0));
                Assert.False(File.Exists(output));
            }
            finally
            {
                if (File.Exists(output))
                {
                    File.Delete(output);
                }
            }

            control.Dispose();
            Assert.Throws<ObjectDisposedException>(() => control.ExtractPages(1));
            Assert.Throws<ObjectDisposedException>(() => control.ExtractPages(SamplePath, 1));
        });
    }

    private static void AssertWidths(byte[] pdf, params float[] expected)
    {
        var actual = Widths(pdf);
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.True(
                Math.Abs(actual[i] - expected[i]) <= WidthTolerance,
                $"page {i + 1} width {actual[i]}");
        }
    }

    private static float[] Widths(byte[] pdf)
    {
        var pin = GCHandle.Alloc(pdf, GCHandleType.Pinned);
        FpdfDocumentT? document = null;
        try
        {
            document = fpdfview.FPDF_LoadMemDocument(pin.AddrOfPinnedObject(), pdf.Length, null)
                ?? throw new InvalidDataException("The extracted PDF could not be loaded.");
            var count = fpdfview.FPDF_GetPageCount(document);
            var widths = new float[count];
            for (var index = 0; index < count; index++)
            {
                var page = fpdfview.FPDF_LoadPage(document, index)
                    ?? throw new InvalidDataException($"Extracted page {index + 1} could not be loaded.");
                try
                {
                    float left = 0;
                    float bottom = 0;
                    float right = 0;
                    float top = 0;
                    if (fpdf_transformpage.FPDFPageGetMediaBox(page, ref left, ref bottom, ref right, ref top) == 0)
                    {
                        throw new InvalidDataException($"Extracted page {index + 1} has no MediaBox.");
                    }

                    widths[index] = right - left;
                }
                finally
                {
                    fpdfview.FPDF_ClosePage(page);
                }
            }

            return widths;
        }
        finally
        {
            if (document is not null)
            {
                fpdfview.FPDF_CloseDocument(document);
            }

            pin.Free();
        }
    }

    private static void UsePdf(byte[] pdf, Action<PdfViewerControl, string> action)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(path, pdf);
        try
        {
            RunSta(() =>
            {
                using var control = new PdfViewerControl();
                control.Load(path);
                action(control, path);
            });
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static byte[] BuildSizedPdf()
    {
        return BuildPdf(
            "<< /Type /Catalog /Pages 2 0 R /Outlines 6 0 R >>",
            "<< /Type /Pages /Count 3 /Kids [3 0 R 4 0 R 5 0 R] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 144 72] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 216 72] >>",
            "<< /Type /Outlines /First 7 0 R /Last 7 0 R /Count 1 >>",
            "<< /Title (Chapter) /Parent 6 0 R /Dest [3 0 R /Fit] >>");
    }

    private static byte[] BuildPdf(params string[] objects)
    {
        var builder = new StringBuilder();
        builder.Append("%PDF-1.4\n");
        var offsets = new int[objects.Length];
        for (var i = 0; i < objects.Length; i++)
        {
            offsets[i] = Encoding.ASCII.GetByteCount(builder.ToString());
            builder.Append(i + 1);
            builder.Append(" 0 obj\n");
            builder.Append(objects[i]);
            builder.Append("\nendobj\n");
        }

        var xref = Encoding.ASCII.GetByteCount(builder.ToString());
        builder.Append("xref\n0 ");
        builder.Append(objects.Length + 1);
        builder.Append("\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            builder.Append(offset.ToString("D10"));
            builder.Append(" 00000 n \n");
        }

        builder.Append("trailer\n<< /Size ");
        builder.Append(objects.Length + 1);
        builder.Append(" /Root 1 0 R >>\nstartxref\n");
        builder.Append(xref);
        builder.Append("\n%%EOF\n");
        return Encoding.ASCII.GetBytes(builder.ToString());
    }

    private static void RunSta(Action action)
    {
        Common.UI.Tests.ThemeManagerTests.EnsurePack();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
