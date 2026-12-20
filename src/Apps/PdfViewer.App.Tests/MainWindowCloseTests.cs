using System.IO;
using System.Windows;
using System.Windows.Controls;
using Common.Core;
using PdfViewer.Tests;
using Xunit;

namespace PdfViewer.App.Tests;

public sealed class MainWindowCloseTests
{
    [Fact]
    public async Task Close_with_maximized_window_does_not_throw()
    {
        var path = TempFiles.File("ui.json");
        try
        {
            var store = new UIPersistence(path);
            await new WindowPlacement().SaveAsync(store, 12, 24, 800, 600, "Normal");
            ViewerTestHost.Run(() =>
            {
                var window = App.CreateMainWindow(store, new WindowPlacement(), HostStampLibrary.Open(path));
                window.WindowState = WindowState.Maximized;
                window.Close();
                ViewerTestHost.Await(window.PlacementSaved);
                var saved = new ViewerTestHost.StateWait();
                ViewerTestHost.Until(() => saved.Is(store, "Maximized"));
            });

            var loaded = new WindowPlacement();
            await loaded.LoadAsync(store);
            Assert.True(loaded.HasPosition);
            Assert.Equal(12, loaded.Left);
            Assert.Equal(24, loaded.Top);
            Assert.Equal(800, loaded.Width);
            Assert.Equal(600, loaded.Height);
            Assert.Equal("Maximized", loaded.State);
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public async Task Finite_normal_bounds_round_trip()
    {
        var path = TempFiles.File("ui.json");
        try
        {
            var store = new UIPersistence(path);
            ViewerTestHost.Run(() =>
            {
                var window = App.CreateMainWindow(store, new WindowPlacement(), HostStampLibrary.Open(path));
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.Left = -20;
                window.Top = 10.5;
                window.Width = 800;
                window.Height = 600;
                window.Close();
                ViewerTestHost.Await(window.PlacementSaved);
                var saved = new ViewerTestHost.StateWait();
                ViewerTestHost.Until(() => saved.Is(store, "Normal"));
            });

            var loaded = new WindowPlacement();
            await loaded.LoadAsync(store);
            Assert.True(loaded.HasPosition);
            Assert.Equal(-20, loaded.Left);
            Assert.Equal(10.5, loaded.Top);
            Assert.Equal(800, loaded.Width);
            Assert.Equal(600, loaded.Height);
            Assert.Equal("Normal", loaded.State);
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Close_reports_a_persistence_fault()
    {
        var blocker = Path.Combine(Path.GetTempPath(), "csi-block-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(blocker, "x");
        try
        {
            var expected = Assert.Throws<IOException>(() => Directory.CreateDirectory(blocker)).Message;
            var store = new UIPersistence(Path.Combine(blocker, "ui.json"));
            ViewerTestHost.Run(() =>
            {
                var window = App.CreateMainWindow(store, new WindowPlacement(), HostStampLibrary.Open(Path.Combine(blocker, "ui.json")));
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.Left = 12;
                window.Top = 24;
                window.Width = 800;
                window.Height = 600;
                window.Close();
                ViewerTestHost.Await(window.PlacementSaved);
                Assert.Equal(expected, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
            });
        }
        finally
        {
            File.Delete(blocker);
        }
    }
}
