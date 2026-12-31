using System.Diagnostics;
using System.IO;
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
}
