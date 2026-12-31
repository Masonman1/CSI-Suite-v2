using System.Diagnostics;
using System.IO;
using PdfLibrary.Builder;
using PdfViewer;
using Xunit;
using Xunit.Abstractions;

namespace PdfViewer.Tests;

public sealed class PageLoadTimingTests
{
    private readonly ITestOutputHelper _output;

    public PageLoadTimingTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void Diagnostic_page_1_show_to_rendered_in_bitmap_and_vector_mode()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "test_page.pdf");
        Measure(path, vector: false);
        Measure(path, vector: true);
    }

    private void Measure(string path, bool vector)
    {
        ViewerTestHost.RunSta(() =>
        {
            using var session = new DocumentSession();
            ViewerTestHost.Await(session.LoadAsync(path));
            if (session.VectorMode != vector)
            {
                session.ToggleVectorMode();
            }

            Assert.Equal(vector, session.VectorMode);
            var pane = DocumentPaneTabs.LaidOutPane();
            var surface = session.Page(1);
            var clock = new Stopwatch();
            var elapsed = -1d;
            EventHandler onRendered = (_, _) =>
            {
                if (elapsed >= 0)
                {
                    return;
                }

                clock.Stop();
                elapsed = clock.Elapsed.TotalMilliseconds;
            };
            surface.Rendered += onRendered;
            clock.Start();
            pane.Show(session, 1, record: false);
            ViewerTestHost.Await(pane.Ready);
            surface.Rendered -= onRendered;
            Assert.True(elapsed >= 0, "PageSurface.Rendered did not fire for page 1.");
            Assert.True(surface.IsRendered);
            Assert.Equal(!vector, surface.IsBitmap);
            var mode = vector ? "vector" : "bitmap";
            _output.WriteLine("page 1 " + mode + " " + elapsed.ToString("0.###") + " ms");
        });
    }

    [Fact]
    public void Diagnostic_page_1_bitmap_step_timings()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "test_page.pdf");
        ViewerTestHost.RunSta(() =>
        {
            using var session = new DocumentSession();
            var steps = new Dictionary<string, double>(StringComparer.Ordinal);
            var stamps = new List<(string Step, double Milliseconds, double LoadMs, double ShowMs)>();
            var stepsGate = new object();
            var loadClock = Stopwatch.StartNew();
            var showClock = new Stopwatch();
            void Record(string step, double milliseconds)
            {
                lock (stepsGate)
                {
                    stamps.Add((step, milliseconds, loadClock.Elapsed.TotalMilliseconds, showClock.IsRunning || showClock.Elapsed.TotalMilliseconds > 0 ? showClock.Elapsed.TotalMilliseconds : -1d));
                    if (!steps.ContainsKey(step))
                    {
                        steps[step] = milliseconds;
                    }
                }
            }

            session.StepSink = Record;
            PageBitmap.StepSink = Record;
            var spawnMs = -1d;
            var spawnGate = new object();
            var polling = new[] { 1 };
            var poll = new Thread(() =>
            {
                while (Volatile.Read(ref polling[0]) == 1)
                {
                    var children = Process.GetProcessesByName("PdfViewer.ThumbnailRenderer");
                    try
                    {
                        if (children.Length > 0)
                        {
                            lock (spawnGate)
                            {
                                if (spawnMs < 0)
                                {
                                    spawnMs = loadClock.Elapsed.TotalMilliseconds;
                                }
                            }

                            return;
                        }
                    }
                    finally
                    {
                        foreach (var child in children)
                        {
                            child.Dispose();
                        }
                    }

                    Thread.Sleep(1);
                }
            })
            {
                IsBackground = true
            };
            poll.Start();
            ViewerTestHost.Await(session.LoadAsync(path));
            Assert.False(session.VectorMode);
            var pane = DocumentPaneTabs.LaidOutPane();
            var surface = session.Page(1);
            var elapsed = -1d;
            var showChildren = Process.GetProcessesByName("PdfViewer.ThumbnailRenderer");
            var childAtShow = showChildren.Length > 0;
            foreach (var child in showChildren)
            {
                child.Dispose();
            }
            EventHandler onRendered = (_, _) =>
            {
                if (elapsed >= 0)
                {
                    return;
                }

                showClock.Stop();
                elapsed = showClock.Elapsed.TotalMilliseconds;
            };
            surface.Rendered += onRendered;
            try
            {
                showClock.Start();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
            }
            finally
            {
                surface.Rendered -= onRendered;
                session.StepSink = null;
                PageBitmap.StepSink = null;
            }

            var applyChildren = Process.GetProcessesByName("PdfViewer.ThumbnailRenderer");
            var childAtApply = applyChildren.Length > 0;
            foreach (var child in applyChildren)
            {
                child.Dispose();
            }

            Assert.True(elapsed >= 0, "PageSurface.Rendered did not fire for page 1.");
            Assert.True(surface.IsRendered);
            Assert.True(surface.IsBitmap);
            Volatile.Write(ref polling[0], 0);
            poll.Join();

            string[] loadOrder =
            [
                "Load PdfMemDocument.Open + FPDF_LoadPage",
                "ThumbnailQueue.Start"
            ];
            string[] order =
            [
                "DocumentPane.Show assign",
                "HydrateAsync",
                "Strip.Activate",
                "Present bind",
                "size lookup",
                "Present SetPosition",
                "Present surface setup",
                "EnsureSizeAsync",
                "EnsureRenderedAsync page lookup",
                "EnsureRenderedAsync start render",
                "StaScheduler queue",
                "PageBitmap.Gate wait",
                "PdfLibrary.EnsureInitialized",
                "GCHandle.Alloc",
                "FPDF_LoadMemDocument",
                "PdfMemDocument construct",
                "FPDF_LoadPage",
                "page size read",
                "bitmap pixel size",
                "FPDFBitmapCreate + FillRect",
                "FPDF_RenderPageBitmap",
                "Marshal.Copy",
                "BitmapSource.Create + Freeze",
                "FPDFBitmapDestroy",
                "FPDF_ClosePage",
                "FPDF_CloseDocument",
                "PdfMemDocument pin free",
                "StaScheduler complete",
                "UI dispatcher wait",
                "ImageDrawing + size cache",
                "PageSurface.Apply",
                "Touch + Trim"
            ];
            foreach (var step in loadOrder)
            {
                if (steps.TryGetValue(step, out var loadMs))
                {
                    _output.WriteLine(step + " " + loadMs.ToString("0.###") + " ms");
                }
                else
                {
                    _output.WriteLine(step + " missing");
                }
            }

            var showSteps = new Dictionary<string, double>(StringComparer.Ordinal);
            lock (stepsGate)
            {
                foreach (var stamp in stamps)
                {
                    if (stamp.ShowMs < 0 || showSteps.ContainsKey(stamp.Step))
                    {
                        continue;
                    }

                    showSteps[stamp.Step] = stamp.Milliseconds;
                }
            }

            var sum = 0d;
            foreach (var step in order)
            {
                if (showSteps.TryGetValue(step, out var milliseconds))
                {
                    _output.WriteLine(step + " " + milliseconds.ToString("0.###") + " ms");
                    if (step != "Strip.Activate" && step != "size lookup" && step != "Touch + Trim")
                    {
                        sum += milliseconds;
                    }
                }
                else if (step == "EnsureSizeAsync" || step == "size lookup")
                {
                    if (step == "size lookup" && showSteps.ContainsKey("EnsureSizeAsync"))
                    {
                        continue;
                    }

                    if (step == "EnsureSizeAsync" && showSteps.ContainsKey("size lookup"))
                    {
                        continue;
                    }

                    _output.WriteLine(step + " missing");
                }
                else
                {
                    _output.WriteLine(step + " missing");
                }
            }

            lock (stepsGate)
            {
                foreach (var stamp in stamps)
                {
                    _output.WriteLine(
                        "stamp " + stamp.Step
                        + " duration " + stamp.Milliseconds.ToString("0.###")
                        + " ms load+" + stamp.LoadMs.ToString("0.###")
                        + " ms show+" + stamp.ShowMs.ToString("0.###") + " ms");
                }
            }

            double spawn;
            lock (spawnGate)
            {
                spawn = spawnMs;
            }

            _output.WriteLine("thumbnail child first spawn load+" + spawn.ToString("0.###") + " ms");
            _output.WriteLine("thumbnail child alive at Show " + childAtShow);
            _output.WriteLine("thumbnail child alive at Apply " + childAtApply);
            _output.WriteLine("sum of steps " + sum.ToString("0.###") + " ms");
            _output.WriteLine("total show to PageSurface.Apply " + elapsed.ToString("0.###") + " ms");
            _output.WriteLine("untimed gap " + (elapsed - sum).ToString("0.###") + " ms");
        });
    }

    [Fact]
    public void Diagnostic_eight_page_thumbnail_arrival()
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
                ViewerTestHost.Open(session, path);
                var clock = Stopwatch.StartNew();
                ViewerTestHost.Until(() =>
                {
                    for (var page = 1; page <= 8; page++)
                    {
                        if (!session.Thumbnails.TryGet(page, out _))
                        {
                            return false;
                        }
                    }

                    return true;
                }, 30000);
                clock.Stop();
                _output.WriteLine("eight-page thumbnails arrived in " + clock.Elapsed.TotalMilliseconds.ToString("0.###") + " ms");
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
