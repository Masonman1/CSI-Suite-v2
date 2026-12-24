using System.IO;
using System.Windows;
using System.Windows.Media;
using PdfLibrary.Builder;
using Xunit;

namespace PdfViewer.Tests;

public sealed class DocumentDirtyTests
{
    [Fact]
    public void Load_starts_clean()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 1);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.False(session.IsDirty);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Markup_change_marks_dirty_and_save_clears()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 1);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.False(session.IsDirty);
                session.Page(1).Layer.Add(new HighlightMarkup([new Rect(36, 36, 48, 12)], Colors.Yellow, SurfaceHighlightDefaults.FallbackOpacity));
                Assert.True(session.IsDirty);
                ViewerTestHost.Await(session.SaveAsync());
                Assert.False(session.IsDirty);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Page_move_marks_dirty_and_reload_clears()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 2);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.False(session.IsDirty);
                Assert.True(session.MovePage(1, 0));
                Assert.True(session.IsDirty);
                ViewerTestHost.Open(session, path);
                Assert.False(session.IsDirty);
            });
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public void Page_insert_marks_dirty_and_save_clears()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var extra = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(path, 1);
            Write(extra, 1);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.False(session.IsDirty);
                Assert.True(ViewerTestHost.Await(session.InsertPagesAsync(extra, 1)));
                Assert.True(session.IsDirty);
                ViewerTestHost.Await(session.SaveAsync());
                Assert.False(session.IsDirty);
            });
        }
        finally
        {
            Delete(path);
            Delete(extra);
        }
    }

    private static void Write(string path, int pages)
    {
        var builder = PdfDocumentBuilder.Create();
        for (var page = 0; page < pages; page++)
        {
            builder.AddPage(content => content.AddText("Page", 72, 520, "Helvetica", 12));
        }

        builder.Save(path);
    }

    private static void Delete(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
