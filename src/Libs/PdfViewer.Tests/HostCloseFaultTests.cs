using System.IO;
using System.Windows.Controls;
using Common.Core;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class HostCloseFaultTests
{
    [Fact]
    public void Close_still_closes_the_window_when_the_save_throws_a_non_persistence_fault()
    {
        var stamps = Path.Combine(Path.GetTempPath(), "csi-close-stamps-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new UIPersistence("csi-close\0.json");
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(store, new WindowPlacement(), new StampLibrary(stamps));
                var closed = false;
                window.Closed += (_, _) => closed = true;
                window.Close();
                var fault = Assert.Throws<ArgumentException>(() => ViewerTestHost.Await(window.PlacementSaved));
                Assert.Contains("Null character", fault.Message, StringComparison.Ordinal);
                ViewerTestHost.Until(() => closed);
                Assert.True(closed);
                Assert.Equal(fault.Message, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
            });
        }
        finally
        {
            if (Directory.Exists(stamps))
            {
                Directory.Delete(stamps, recursive: true);
            }
        }
    }
}
