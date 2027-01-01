using System.IO;
using System.Windows;
using System.Windows.Controls;
using Common.Core;
using PdfViewer;
using PdfViewer.Surface;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class SurfaceHostCloseTests
{
    [Fact]
    public async Task Close_with_maximized_window_does_not_throw()
    {
        var path = TempFiles.NewPath();
        try
        {
            var store = new UIPersistence(path);
            await new WindowPlacement().SaveAsync(store, 12, 24, 800, 600, "Normal");
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(store, new WindowPlacement(), HostStampLibrary.Open(path));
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
        var path = TempFiles.NewPath();
        try
        {
            var store = new UIPersistence(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(store, new WindowPlacement(), HostStampLibrary.Open(path))
                {
                    WindowStartupLocation = WindowStartupLocation.Manual,
                    Left = -20,
                    Top = 10.5,
                    Width = 800,
                    Height = 600
                };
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
            ViewerTestHost.Run(() =>
            {
                var restored = new SurfaceHostWindow(store, loaded, HostStampLibrary.Open(path));
                try
                {
                    Assert.Equal(-20, restored.Left);
                    Assert.Equal(10.5, restored.Top);
                    Assert.Equal(800, restored.Width);
                    Assert.Equal(600, restored.Height);
                    Assert.Equal(WindowState.Normal, restored.WindowState);
                }
                finally
                {
                    restored.Close();
                    ViewerTestHost.Await(restored.PlacementSaved);
                }
            });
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
                var window = new SurfaceHostWindow(store, new WindowPlacement(), HostStampLibrary.Open(Path.Combine(blocker, "ui.json")))
                {
                    WindowStartupLocation = WindowStartupLocation.Manual,
                    Left = 12,
                    Top = 24,
                    Width = 800,
                    Height = 600
                };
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
