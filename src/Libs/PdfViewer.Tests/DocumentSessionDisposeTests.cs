using System.Diagnostics;
using System.IO;
using PdfLibrary.Builder;
using Xunit;

namespace PdfViewer.Tests;

public sealed class DocumentSessionDisposeTests
{
    [Fact]
    public void Dispose_returns_immediately_while_background_work_is_running()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 80; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                var session = new DocumentSession();
                var loading = session.LoadAsync(path);
                Assert.False(loading.IsCompleted);
                var clock = Stopwatch.StartNew();
                session.Dispose();
                clock.Stop();
                Assert.True(clock.ElapsedMilliseconds < 250);
                Assert.False(loading.IsCompleted);
                Assert.Throws<ObjectDisposedException>(() => session.Page(1));
                ViewerTestHost.Until(() => loading.IsCompleted, 10000);
                _ = loading.Exception;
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

    [Fact]
    public void Dispose_during_LoadAsync_leaves_session_fields_cleared()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 80; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                var session = new DocumentSession();
                var loading = session.LoadAsync(path);
                Assert.False(loading.IsCompleted);
                session.Dispose();
                ViewerTestHost.Until(() => loading.IsCompleted, 10000);
                _ = loading.Exception;
                Assert.Null(session.Path);
                Assert.Equal(0, session.PageCount);
                Assert.Empty(session.Bookmarks);
                Assert.Empty(session.Pages);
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

    [Fact]
    public void Dispose_during_InsertPagesAsync_leaves_session_fields_cleared()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var extra = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 80; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            var extraBuilder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 80; page++)
            {
                extraBuilder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            extraBuilder.Save(extra);
            ViewerTestHost.RunSta(() =>
            {
                var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var inserting = session.InsertPagesAsync(extra, 1);
                Assert.False(inserting.IsCompleted);
                session.Dispose();
                ViewerTestHost.Until(() => inserting.IsCompleted, 10000);
                _ = inserting.Exception;
                Assert.Null(session.Path);
                Assert.Equal(0, session.PageCount);
                Assert.Empty(session.Bookmarks);
                Assert.Empty(session.Pages);
                Assert.False(session.IsDirty);
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            if (File.Exists(extra))
            {
                File.Delete(extra);
            }
        }
    }

    [Fact]
    public void Dispose_during_SaveAsync_leaves_session_fields_cleared()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 80; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var saving = session.SaveAsync();
                Assert.False(saving.IsCompleted);
                session.Dispose();
                ViewerTestHost.Until(() => saving.IsCompleted, 10000);
                _ = saving.Exception;
                Assert.Null(session.Path);
                Assert.Equal(0, session.PageCount);
                Assert.Empty(session.Bookmarks);
                Assert.Empty(session.Pages);
                Assert.False(session.IsDirty);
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

    [Fact]
    public void Dispose_during_EnsureSizesAsync_leaves_session_fields_cleared()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 80; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var sizing = session.EnsureSizesAsync();
                Assert.False(sizing.IsCompleted);
                session.Dispose();
                ViewerTestHost.Until(() => sizing.IsCompleted, 10000);
                _ = sizing.Exception;
                Assert.Null(session.Path);
                Assert.Equal(0, session.PageCount);
                Assert.Empty(session.Bookmarks);
                Assert.Empty(session.Pages);
                Assert.False(session.IsDirty);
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

    [Fact]
    public void Dispose_cancels_thumbnail_work_without_waiting()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 40; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                var session = new DocumentSession();
                var ready = 0;
                session.Thumbnails.Ready += (_, _) => ready++;
                ViewerTestHost.Open(session, path);
                ViewerTestHost.Until(() => ready > 0, 10000);
                var clock = Stopwatch.StartNew();
                session.Dispose();
                clock.Stop();
                Assert.True(clock.ElapsedMilliseconds < 250);
                var after = ready;
                var deadline = Environment.TickCount64 + 300;
                ViewerTestHost.Until(() => Environment.TickCount64 >= deadline, 1000);
                Assert.Equal(after, ready);
                Assert.False(session.Thumbnails.TryGet(1, out _));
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
}
