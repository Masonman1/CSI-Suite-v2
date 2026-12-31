using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ThumbnailQueueTests
{
    [Fact]
    public void Open_enqueues_every_page_and_raises_ready_as_each_snapshot_finishes()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                var ready = new List<int>();
                session.Thumbnails.Ready += (_, e) => ready.Add(e.Page);
                ViewerTestHost.Open(session, path);
                Assert.Single(session.Pages);
                Assert.True(session.Pages.ContainsKey(1));
                Assert.False(session.Pages.ContainsKey(2));
                ViewerTestHost.Until(() => ready.Count == 3, 10000);
                Assert.Equal(new[] { 1, 2, 3 }, ready);
                Assert.True(session.Thumbnails.TryGet(1, out var first));
                Assert.True(session.Thumbnails.TryGet(2, out var second));
                Assert.True(session.Thumbnails.TryGet(3, out var third));
                Assert.True(first.IsFrozen);
                Assert.True(second.PixelWidth > 0);
                Assert.True(third.PixelHeight > 0);
                Assert.Single(session.Pages);
                Assert.False(session.Pages.ContainsKey(2));
                Assert.False(session.Pages.ContainsKey(3));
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
    public void Load_holds_thumbnails_until_first_paint_and_resumes_after_supersede()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 8; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                var readyBeforePaint = 0;
                var painted = false;
                session.Thumbnails.Ready += (_, _) =>
                {
                    if (!painted)
                    {
                        readyBeforePaint++;
                    }
                };
                ViewerTestHost.Await(session.LoadAsync(path));
                if (session.VectorMode)
                {
                    session.ToggleVectorMode();
                }

                Assert.False(session.VectorMode);
                Assert.False(session.Thumbnails.TryGet(1, out _));
                var pane = DocumentPaneTabs.LaidOutPane();
                var first = session.Page(1);
                var readyAtPaint = -1;
                var thumbAtPaint = false;
                EventHandler onFirst = (_, _) =>
                {
                    painted = true;
                    readyAtPaint = readyBeforePaint;
                    thumbAtPaint = session.Thumbnails.TryGet(1, out _);
                };
                first.Rendered += onFirst;
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                first.Rendered -= onFirst;
                Assert.Equal(0, readyAtPaint);
                Assert.False(thumbAtPaint);
                Assert.True(first.IsRendered);
                Assert.True(painted);
                ViewerTestHost.Until(() => ThumbnailsReady(session), 10000);

                using var superseded = new DocumentSession();
                var supersededPainted = false;
                ViewerTestHost.Await(superseded.LoadAsync(path));
                if (superseded.VectorMode)
                {
                    superseded.ToggleVectorMode();
                }

                Assert.False(superseded.VectorMode);
                Assert.False(superseded.Thumbnails.TryGet(1, out _));
                var secondPane = DocumentPaneTabs.LaidOutPane();
                var second = superseded.Page(2);
                EventHandler onSecond = (_, _) => supersededPainted = true;
                second.Rendered += onSecond;
                secondPane.Show(superseded, 1, record: false);
                secondPane.Show(superseded, 2, record: false);
                ViewerTestHost.Await(secondPane.Ready);
                second.Rendered -= onSecond;
                Assert.True(second.IsRendered);
                Assert.True(supersededPainted);
                Assert.Equal(2, secondPane.Number);
                ViewerTestHost.Until(() => ThumbnailsReady(superseded), 10000);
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

    private static bool ThumbnailsReady(DocumentSession session)
    {
        for (var page = 1; page <= session.PageCount; page++)
        {
            if (!session.Thumbnails.TryGet(page, out _))
            {
                return false;
            }
        }

        return true;
    }

    [Fact]
    public void Snapshots_use_the_existing_page_renderer_at_thumbnail_dpi()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var pdf = File.ReadAllBytes(path);
            ViewerTestHost.RunSta(() =>
            {
                using var queue = new ThumbnailQueue(System.Windows.Threading.Dispatcher.CurrentDispatcher);
                BitmapSource? snapshot = null;
                queue.Ready += (_, e) => snapshot = e.Image;
                queue.Start(pdf, 1);
                ViewerTestHost.Until(() => snapshot is not null, 10000);
                var expected = PageBitmap.Render(pdf, 1, BitmapDpi.Thumbnail).Image;
                var full = PageBitmap.Render(pdf, 1, BitmapDpi.Default).Image;
                Assert.Equal(expected.PixelWidth, snapshot!.PixelWidth);
                Assert.Equal(expected.PixelHeight, snapshot.PixelHeight);
                Assert.True(snapshot.PixelWidth < full.PixelWidth);
                Assert.True(snapshot.PixelHeight < full.PixelHeight);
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
    public void Snapshots_are_taken_once_and_stay_after_later_markups()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-thumb-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                ViewerTestHost.Until(() => session.Thumbnails.TryGet(1, out _), 10000);
                Assert.True(session.Thumbnails.TryGet(1, out var before));
                var surface = session.Pages[1];
                var defaults = ViewerTestHost.Await(SurfaceToolDefaults.OpenAsync(new UIPersistence(storePath), SurfaceToolKind.Rectangle));
                surface.Attach(new RectangleTool(session.Markup, surface.Overlay, defaults));
                surface.PointerDown(new Point(40, 50));
                surface.PointerMove(new Point(90, 100));
                surface.PointerUp(new Point(140, 180));
                Assert.IsType<RectangleMarkup>(Assert.Single(session.Markup.Items));
                Assert.True(session.Thumbnails.TryGet(1, out var after));
                Assert.Same(before, after);
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            var folder = Path.GetDirectoryName(storePath);
            if (folder is not null && Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public void Document_change_cancels_the_previous_queue()
    {
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 40; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(first);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Next", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Doc", 72, 520, "Helvetica", 12))
                .Save(second);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                var ready = new List<int>();
                var switched = false;
                session.Thumbnails.Ready += (_, e) =>
                {
                    if (switched)
                    {
                        Assert.InRange(e.Page, 1, 2);
                    }

                    ready.Add(e.Page);
                };
                ViewerTestHost.Open(session, first);
                ViewerTestHost.Until(() => ready.Count > 0, 10000);
                switched = true;
                ready.Clear();
                ViewerTestHost.Open(session, second);
                ViewerTestHost.Until(() => session.Thumbnails.TryGet(1, out _) && session.Thumbnails.TryGet(2, out _), 10000);
                Assert.Equal(2, session.PageCount);
                Assert.True(session.Thumbnails.TryGet(1, out _));
                Assert.True(session.Thumbnails.TryGet(2, out _));
                Assert.False(session.Thumbnails.TryGet(3, out _));
            });
        }
        finally
        {
            if (File.Exists(first))
            {
                File.Delete(first);
            }

            if (File.Exists(second))
            {
                File.Delete(second);
            }
        }
    }

    [Fact]
    public void Run_returns_when_the_token_is_already_cancelled()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var pdf = File.ReadAllBytes(path);
            ViewerTestHost.RunSta(() =>
            {
                using var queue = new ThumbnailQueue(System.Windows.Threading.Dispatcher.CurrentDispatcher);
                using var cancel = new CancellationTokenSource();
                cancel.Cancel();
                queue.Run(pdf, 1, cancel.Token);
                Assert.False(queue.TryGet(1, out _));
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
    public void Run_reports_a_render_fault_and_keeps_going()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var pdf = File.ReadAllBytes(path);
            ViewerTestHost.RunSta(() =>
            {
                using var queue = new ThumbnailQueue(System.Windows.Threading.Dispatcher.CurrentDispatcher);
                string? fault = null;
                queue.Report = message => fault = message;
                queue.Run(pdf, 2, CancellationToken.None);
                Assert.Equal(PdfPageRenderer.NoDocument, fault);
                Assert.True(queue.TryGet(1, out _));
                Assert.False(queue.TryGet(2, out _));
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
    public void Start_reports_a_thumbnail_job_fault()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var pdf = File.ReadAllBytes(path);
            ViewerTestHost.RunSta(() =>
            {
                using var queue = new ThumbnailQueue(System.Windows.Threading.Dispatcher.CurrentDispatcher);
                string? fault = null;
                queue.Report = message => fault = message;
                queue.Start(pdf, 2);
                ViewerTestHost.Until(() => fault is not null, 10000);
                Assert.Equal(PdfPageRenderer.NoDocument, fault);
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
    public void Cancel_during_render_does_not_fault_the_job()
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
            var pdf = File.ReadAllBytes(path);
            ViewerTestHost.RunSta(() =>
            {
                using var queue = new ThumbnailQueue(System.Windows.Threading.Dispatcher.CurrentDispatcher);
                string? fault = null;
                queue.Report = message => fault = message;
                queue.Start(pdf, 40);
                queue.Cancel();
                BitmapSource? snapshot = null;
                queue.Ready += (_, e) => snapshot = e.Image;
                queue.Start(pdf, 1);
                ViewerTestHost.Until(() => snapshot is not null, 10000);
                Assert.Null(fault);
                Assert.True(queue.TryGet(1, out _));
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
    public void Cancel_disposes_the_token_source_and_a_later_start_still_renders()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var pdf = File.ReadAllBytes(path);
            ViewerTestHost.RunSta(() =>
            {
                using var queue = new ThumbnailQueue(System.Windows.Threading.Dispatcher.CurrentDispatcher);
                queue.Start(pdf, 1);
                queue.Cancel();
                queue.Cancel();
                BitmapSource? snapshot = null;
                queue.Ready += (_, e) => snapshot = e.Image;
                queue.Start(pdf, 1);
                ViewerTestHost.Until(() => snapshot is not null, 10000);
                Assert.True(queue.TryGet(1, out _));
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
    public void Close_cancels_the_queue_cleanly()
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
                session.Dispose();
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

    [Fact]
    public void Bytes_without_a_file_path_still_produce_thumbnails()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            var pdf = File.ReadAllBytes(path);
            File.Delete(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Await(session.LoadBytesAsync(pdf));
                Assert.False(session.HasPath);
                ViewerTestHost.Await(session.EnsureRenderedAsync(1));
                ViewerTestHost.Until(() => session.Thumbnails.TryGet(1, out _) && session.Thumbnails.TryGet(2, out _), 10000);
                Assert.True(session.Thumbnails.TryGet(1, out var first));
                Assert.True(session.Thumbnails.TryGet(2, out var second));
                Assert.True(first.IsFrozen);
                Assert.True(second.PixelWidth > 0);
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
    public void Cancel_during_a_thumbnail_kills_the_child()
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
            var pdf = File.ReadAllBytes(path);
            ViewerTestHost.RunSta(() =>
            {
                using var queue = new ThumbnailQueue(System.Windows.Threading.Dispatcher.CurrentDispatcher);
                queue.Start(pdf, 40);
                ViewerTestHost.Until(() => Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length > 0, 10000);
                queue.Cancel();
                ViewerTestHost.Until(() => Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length == 0, 10000);
                Assert.Empty(Process.GetProcessesByName("PdfViewer.ThumbnailRenderer"));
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
    public void Dispose_during_a_thumbnail_kills_the_child()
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
            var pdf = File.ReadAllBytes(path);
            ViewerTestHost.RunSta(() =>
            {
                var queue = new ThumbnailQueue(System.Windows.Threading.Dispatcher.CurrentDispatcher);
                queue.Start(pdf, 40);
                ViewerTestHost.Until(() => Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length > 0, 10000);
                queue.Dispose();
                ViewerTestHost.Until(() => Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length == 0, 10000);
                Assert.Empty(Process.GetProcessesByName("PdfViewer.ThumbnailRenderer"));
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
    public void Two_open_tabs_each_produce_their_own_thumbnails()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-thumbs-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(firstPath);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Four", 72, 520, "Helvetica", 12))
                .Save(secondPath);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(firstPath));
                    var first = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => first.Pages.ContainsKey(1) && first.Pages[1].IsRendered, 10000);
                    ViewerTestHost.Await(window.OpenDocumentAsync(secondPath));
                    var second = Assert.IsType<DocumentSession>(window.Session);
                    Assert.NotSame(first, second);
                    ViewerTestHost.Until(() => second.Pages.ContainsKey(1) && second.Pages[1].IsRendered, 10000);
                    ViewerTestHost.Until(() => ThumbnailsReady(first) && ThumbnailsReady(second), 10000);
                    Assert.True(first.Thumbnails.TryGet(1, out _));
                    Assert.True(first.Thumbnails.TryGet(2, out _));
                    Assert.True(second.Thumbnails.TryGet(1, out _));
                    Assert.True(second.Thumbnails.TryGet(2, out _));
                    Assert.Equal(2, DocumentPaneTabs.HostStrip(window).Items.Count);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            if (File.Exists(firstPath))
            {
                File.Delete(firstPath);
            }

            if (File.Exists(secondPath))
            {
                File.Delete(secondPath);
            }

            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [Fact]
    public void Closing_a_tab_while_its_child_is_running_kills_that_child_and_leaves_the_other_tab_working()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-thumbs-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            var firstBuilder = PdfDocumentBuilder.Create();
            var secondBuilder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 40; page++)
            {
                firstBuilder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
                secondBuilder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            firstBuilder.Save(firstPath);
            secondBuilder.Save(secondPath);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(firstPath));
                    var first = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => first.Pages.ContainsKey(1) && first.Pages[1].IsRendered, 10000);
                    ViewerTestHost.Until(() => Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length > 0, 10000);
                    ViewerTestHost.Await(window.OpenDocumentAsync(secondPath));
                    var second = Assert.IsType<DocumentSession>(window.Session);
                    Assert.NotSame(first, second);
                    ViewerTestHost.Until(() => second.Pages.ContainsKey(1) && second.Pages[1].IsRendered, 10000);
                    ViewerTestHost.Until(() => Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length > 0, 10000);
                    DocumentPaneTabs.CloseTab(DocumentPaneTabs.HostStrip(window), 0);
                    ViewerTestHost.Until(() => first.Path is null && first.PageCount == 0, 10000);
                    Assert.Null(first.Path);
                    Assert.Equal(0, first.PageCount);
                    Assert.Same(second, window.Session);
                    ViewerTestHost.Until(() => ThumbnailsReady(second), 10000);
                    Assert.True(second.Thumbnails.TryGet(1, out _));
                    Assert.True(second.Thumbnails.TryGet(40, out _));
                    ViewerTestHost.Until(() => Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length == 0, 10000);
                    Assert.Empty(Process.GetProcessesByName("PdfViewer.ThumbnailRenderer"));
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            if (File.Exists(firstPath))
            {
                File.Delete(firstPath);
            }

            if (File.Exists(secondPath))
            {
                File.Delete(secondPath);
            }

            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [Fact]
    public void Closing_the_host_window_kills_remaining_thumbnail_children()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-thumbs-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 40; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                ViewerTestHost.Await(window.OpenDocumentAsync(path));
                var session = Assert.IsType<DocumentSession>(window.Session);
                ViewerTestHost.Until(() => session.Pages.ContainsKey(1) && session.Pages[1].IsRendered, 10000);
                ViewerTestHost.Until(() => Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length > 0, 10000);
                window.Close();
                ViewerTestHost.Await(window.PlacementSaved);
                Assert.Null(session.Path);
                Assert.Equal(0, session.PageCount);
                ViewerTestHost.Until(() => Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length == 0, 10000);
                Assert.Empty(Process.GetProcessesByName("PdfViewer.ThumbnailRenderer"));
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
}
