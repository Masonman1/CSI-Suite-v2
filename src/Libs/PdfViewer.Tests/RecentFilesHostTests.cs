using System.IO;
using System.Windows;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class RecentFilesHostTests
{
    [Fact]
    public void Successful_open_records_the_path_and_a_failed_open_does_not()
    {
        var storePath = Path.Combine(Path.GetTempPath(), "csi-recent-" + Guid.NewGuid().ToString("N"), "ui.json");
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Write(first, "One");
            Write(second, "Two");
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(first));
                    ViewerTestHost.Until(() => window.Session?.PageCount == 1);
                    ViewerTestHost.Await(window.OpenDocumentAsync(second));
                    ViewerTestHost.Until(() => window.Session?.Path == second);
                    ViewerTestHost.Await(window.OpenDocumentAsync(missing));
                    var recent = ViewerTestHost.Await(window.RecentFilesAsync());
                    Assert.Equal(new[] { second, first }, recent);
                    Assert.DoesNotContain(missing, recent);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });

            var loaded = ViewerTestHost.Await(RecentFiles.LoadAsync(new UIPersistence(storePath)));
            Assert.Equal(new[] { second, first }, loaded);
        }
        finally
        {
            Delete(storePath);
            DeleteFile(first);
            DeleteFile(second);
        }
    }

    [Fact]
    public void Shown_window_applies_the_stored_maximized_state()
    {
        var storePath = Path.Combine(Path.GetTempPath(), "csi-place-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            var store = new UIPersistence(storePath);
            ViewerTestHost.Await(new WindowPlacement().SaveAsync(store, 12, 24, 800, 600, "Maximized"));
            var placement = new WindowPlacement();
            ViewerTestHost.Await(placement.LoadAsync(store));
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(
                    store,
                    placement,
                    new StampLibrary(Path.Combine(Path.GetDirectoryName(storePath)!, "stamps")));
                try
                {
                    window.Show();
                    ViewerTestHost.Until(() => window.IsLoaded && window.WindowState == WindowState.Maximized);
                    Assert.Equal(WindowState.Maximized, window.WindowState);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });

            var loaded = new WindowPlacement();
            ViewerTestHost.Await(loaded.LoadAsync(store));
            Assert.Equal("Maximized", loaded.State);
            Assert.Equal(800, loaded.Width);
            Assert.Equal(600, loaded.Height);
        }
        finally
        {
            Delete(storePath);
        }
    }

    private static void Write(string path, string text)
    {
        PdfDocumentBuilder.Create()
            .AddPage(page => page.AddText(text, 72, 520, "Helvetica", 12))
            .Save(path);
    }

    private static void Delete(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void DeleteFile(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
