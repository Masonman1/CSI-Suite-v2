using System.IO;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Windows.Threading;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PdfSplitTests
{
    private static string SamplePath => Path.Combine(AppContext.BaseDirectory, "sample.pdf");

    [Fact]
    public void SplitByPage_writes_one_named_file_per_bookmark_page_beside_the_source()
    {
        UsePdf(BuildOutlinePdf(), (control, path) =>
        {
            var before = File.ReadAllBytes(path);
            control.CurrentPage = 2;
            control.Zoom = 2;
            control.RenameBookmark(control.Bookmarks[0], "Renamed");

            var files = control.SplitByPage();
            var folder = Folder(path);

            Assert.Equal(new[] { "Chapter.pdf", "Section.pdf" }, Names(files));
            Assert.Equal(2, files.Count);
            Assert.All(files, file => Assert.Equal(folder, Path.GetDirectoryName(file)));
            Assert.Equal(files, Directory.GetFiles(folder).OrderBy(file => file, StringComparer.OrdinalIgnoreCase));
            Assert.All(files, file => Assert.Equal(1, PageCount(file)));
            Assert.Equal(before, File.ReadAllBytes(path));
            Assert.Equal(2, control.CurrentPage);
            Assert.Equal(2d, control.Zoom);
            Assert.Equal("Renamed", control.Bookmarks[0].Title);
            Assert.Equal("Section", control.Bookmarks[0].Children[0].Title);
            Assert.Equal(2, control.PageCount);
        });
    }

    [Fact]
    public void SplitByPage_uses_page_labels_when_a_page_has_no_bookmark()
    {
        UsePdf(BuildLabelPdf(), (control, path) =>
        {
            var files = control.SplitByPage(" ");
            Assert.Equal(new[] { "Sec-1.pdf", "Sec-2.pdf" }, Names(files));
            Assert.All(files, file => Assert.Equal(Folder(path), Path.GetDirectoryName(file)));
            Assert.All(files, file => Assert.Equal(1, PageCount(file)));
        });
    }

    [Fact]
    public void SplitByPage_falls_back_to_page_numbers()
    {
        UsePdf(BuildPlainPdf(), (control, _) =>
        {
            var files = control.SplitByPage();
            Assert.Equal(new[] { "Page 1.pdf", "Page 2.pdf" }, Names(files));
            Assert.All(files, file => Assert.Equal(1, PageCount(file)));
        });
    }

    [Fact]
    public void SplitByPage_numbers_duplicate_names()
    {
        UsePdf(BuildDuplicatePdf(), (control, _) =>
        {
            var files = control.SplitByPage();
            Assert.Equal(new[] { "Notes.pdf", "Notes (2).pdf" }, Names(files));
        });
    }

    [Fact]
    public void SplitByPage_replaces_invalid_file_name_characters()
    {
        UsePdf(BuildInvalidNamePdf(), (control, _) =>
        {
            var files = control.SplitByPage();
            var file = Assert.Single(files);
            Assert.Equal("A_B_C.pdf", Path.GetFileName(file));
            Assert.Equal(1, PageCount(file));
        });
    }

    [Fact]
    public void SplitByPage_with_a_path_writes_beside_that_file_and_leaves_the_loaded_document()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        var folder = Folder(path);
        File.WriteAllBytes(path, BuildOutlinePdf());
        try
        {
            RunSta(() =>
            {
                using var control = new PdfViewerControl();
                control.Load(SamplePath);
                control.CurrentPage = 2;
                control.Zoom = 2;
                var files = control.SplitByPage(path);
                Assert.Equal(new[] { "Chapter.pdf", "Section.pdf" }, Names(files));
                Assert.All(files, file => Assert.Equal(folder, Path.GetDirectoryName(file)));
                Assert.Equal(2, control.CurrentPage);
                Assert.Equal(2d, control.Zoom);
                Assert.Empty(control.Bookmarks);
                Assert.Equal(1, PageCount(files[0]));
            });
        }
        finally
        {
            Delete(folder);
            File.Delete(path);
        }
    }

    [Fact]
    public void SplitByPage_rejects_a_missing_document_and_a_missing_file()
    {
        RunSta(() =>
        {
            using var control = new PdfViewerControl();
            Assert.Throws<InvalidOperationException>(() => control.SplitByPage());
            Assert.Throws<InvalidOperationException>(() => control.SplitByPage(" "));

            control.Load(SamplePath);
            var missing = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
            Assert.Throws<FileNotFoundException>(() => control.SplitByPage(missing));

            control.Dispose();
            Assert.Throws<ObjectDisposedException>(() => control.SplitByPage(SamplePath));
        });
    }

    private static string[] Names(IReadOnlyList<string> files)
    {
        return files.Select(Path.GetFileName).ToArray()!;
    }

    private static string Folder(string path)
    {
        var fullPath = Path.GetFullPath(path);
        return Path.Combine(Path.GetDirectoryName(fullPath)!, Path.GetFileNameWithoutExtension(fullPath));
    }

    private static int PageCount(string path)
    {
        using var control = new PdfViewerControl();
        control.Load(path);
        return control.PageCount;
    }

    private static void UsePdf(byte[] pdf, Action<PdfViewerControl, string> action)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        var folder = Folder(path);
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
            Delete(folder);
            File.Delete(path);
        }
    }

    private static void Delete(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }

    private static byte[] BuildOutlinePdf()
    {
        return BuildPdf(
            "<< /Type /Catalog /Pages 2 0 R /Outlines 5 0 R >>",
            "<< /Type /Pages /Count 2 /Kids [3 0 R 4 0 R] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Type /Outlines /First 6 0 R /Last 9 0 R /Count 5 >>",
            "<< /Title (Chapter) /Parent 5 0 R /Next 7 0 R /Dest [3 0 R /Fit] /First 10 0 R /Last 10 0 R /Count 1 >>",
            "<< /Title (End) /Parent 5 0 R /Prev 6 0 R /Next 8 0 R /A << /S /GoTo /D [4 0 R /Fit] >> >>",
            "<< /Title (Link) /Parent 5 0 R /Prev 7 0 R /Next 9 0 R /A << /S /URI /URI (https://example.test) >> >>",
            "<< /Title <FEFF00430061006600E9> /Parent 5 0 R /Prev 8 0 R /Dest [3 0 R /Fit] >>",
            "<< /Title (Section) /Parent 6 0 R /Dest [4 0 R /Fit] >>");
    }

    private static byte[] BuildLabelPdf()
    {
        return BuildPdf(
            "<< /Type /Catalog /Pages 2 0 R /PageLabels 5 0 R >>",
            "<< /Type /Pages /Count 2 /Kids [3 0 R 4 0 R] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Nums [ 0 << /S /D /P (Sec-) >> ] >>");
    }

    private static byte[] BuildPlainPdf()
    {
        return BuildPdf(
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Count 2 /Kids [3 0 R 4 0 R] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>");
    }

    private static byte[] BuildDuplicatePdf()
    {
        return BuildPdf(
            "<< /Type /Catalog /Pages 2 0 R /Outlines 5 0 R >>",
            "<< /Type /Pages /Count 2 /Kids [3 0 R 4 0 R] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Type /Outlines /First 6 0 R /Last 7 0 R /Count 2 >>",
            "<< /Title (Notes) /Parent 5 0 R /Next 7 0 R /Dest [3 0 R /Fit] >>",
            "<< /Title (Notes) /Parent 5 0 R /Prev 6 0 R /Dest [4 0 R /Fit] >>");
    }

    private static byte[] BuildInvalidNamePdf()
    {
        return BuildPdf(
            "<< /Type /Catalog /Pages 2 0 R /Outlines 4 0 R >>",
            "<< /Type /Pages /Count 1 /Kids [3 0 R] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Type /Outlines /First 5 0 R /Last 5 0 R /Count 1 >>",
            "<< /Title (A/B:C) /Parent 4 0 R /Dest [3 0 R /Fit] >>");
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
