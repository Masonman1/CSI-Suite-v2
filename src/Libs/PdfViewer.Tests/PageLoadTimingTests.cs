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
            ViewerTestHost.Await(session.LoadAsync(path));
            Assert.False(session.VectorMode);
            var pane = DocumentPaneTabs.LaidOutPane();
            var surface = session.Page(1);
            var steps = new Dictionary<string, double>(StringComparer.Ordinal);
            var stepsGate = new object();
            void Record(string step, double milliseconds)
            {
                lock (stepsGate)
                {
                    if (!steps.ContainsKey(step))
                    {
                        steps[step] = milliseconds;
                    }
                }
            }

            session.StepSink = Record;
            PageBitmap.StepSink = Record;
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
            try
            {
                clock.Start();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
            }
            finally
            {
                surface.Rendered -= onRendered;
                session.StepSink = null;
                PageBitmap.StepSink = null;
            }

            Assert.True(elapsed >= 0, "PageSurface.Rendered did not fire for page 1.");
            Assert.True(surface.IsRendered);
            Assert.True(surface.IsBitmap);

            string[] order =
            [
                "EnsureSizeAsync",
                "size lookup",
                "PageBitmap.Gate wait",
                "PdfMemDocument.Open",
                "FPDF_LoadPage + size read",
                "FPDFBitmapCreate + FillRect",
                "FPDF_RenderPageBitmap",
                "Marshal.Copy",
                "BitmapSource.Create + Freeze",
                "UI thread + PageSurface.Apply"
            ];
            var sum = 0d;
            var sizeLogged = false;
            foreach (var step in order)
            {
                if (step == "EnsureSizeAsync" || step == "size lookup")
                {
                    if (sizeLogged)
                    {
                        continue;
                    }

                    if (steps.TryGetValue("EnsureSizeAsync", out var ensureMs))
                    {
                        _output.WriteLine("EnsureSizeAsync " + ensureMs.ToString("0.###") + " ms");
                        sum += ensureMs;
                        sizeLogged = true;
                        continue;
                    }

                    if (steps.TryGetValue("size lookup", out var lookupMs))
                    {
                        _output.WriteLine("EnsureSizeAsync (size lookup) " + lookupMs.ToString("0.###") + " ms");
                        sum += lookupMs;
                        sizeLogged = true;
                        continue;
                    }

                    _output.WriteLine("EnsureSizeAsync (size lookup) missing");
                    sizeLogged = true;
                    continue;
                }

                if (steps.TryGetValue(step, out var milliseconds))
                {
                    _output.WriteLine(step + " " + milliseconds.ToString("0.###") + " ms");
                    sum += milliseconds;
                }
                else
                {
                    _output.WriteLine(step + " missing");
                }
            }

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
