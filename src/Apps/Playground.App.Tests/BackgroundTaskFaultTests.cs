using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class BackgroundTaskFaultTests
{
    [Fact]
    public void Continuous_clip_render_failure_is_reported()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var pane = Assert.IsType<Grid>(window.FindName("PrimaryPane"));
                    Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => TryPaneScroll(pane) is ScrollViewer found && found.Visibility == Visibility.Visible, 10000);
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    session.Dispose();
                    Menu(window, "Zoom in").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    var fault = Assert.IsType<TextBlock>(window.FindName("Fault"));
                    ViewerTestHost.Until(() => fault.Text.Length > 0, 10000);
                    Assert.Contains("disposed", fault.Text, StringComparison.OrdinalIgnoreCase);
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
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Text_supply_failure_is_reported()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    session.Dispose();
                    Assert.IsType<Button>(window.FindName("SelectTextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var fault = Assert.IsType<TextBlock>(window.FindName("Fault"));
                    ViewerTestHost.Until(() => fault.Text.Length > 0, 10000);
                    Assert.Contains("disposed", fault.Text, StringComparison.OrdinalIgnoreCase);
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
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Band_attach_failure_is_reported()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                DocumentSession? session = null;
                FieldInfo? disposed = null;
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("HighlightButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar")).Visibility == Visibility.Visible
                        && session.FragmentReads > 0);
                    var surface = session.Pages[1];
                    disposed = typeof(DocumentSession).GetField("_disposed", BindingFlags.Instance | BindingFlags.NonPublic);
                    Assert.NotNull(disposed);
                    disposed.SetValue(session, true);
                    var reaction = typeof(SurfaceHostWindow).GetField("_reaction", BindingFlags.Instance | BindingFlags.NonPublic);
                    Assert.NotNull(reaction);
                    var attach = typeof(SurfaceReaction).GetMethod("AttachShown", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(int), typeof(PageSurface)]);
                    Assert.NotNull(attach);
                    attach.Invoke(reaction.GetValue(window), [1, surface]);
                    var fault = Assert.IsType<TextBlock>(window.FindName("Fault"));
                    ViewerTestHost.Until(() => fault.Text.Length > 0, 10000);
                    Assert.Contains("disposed", fault.Text, StringComparison.OrdinalIgnoreCase);
                }
                finally
                {
                    disposed?.SetValue(session, false);
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Thumbnail_job_failure_is_reported()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var pdf = File.ReadAllBytes(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    session.Thumbnails.Start(pdf, 2);
                    var fault = Assert.IsType<TextBlock>(window.FindName("Fault"));
                    ViewerTestHost.Until(() => fault.Text.Length > 0, 10000);
                    Assert.Equal(PdfPageRenderer.NoDocument, fault.Text);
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
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Cancelled_thumbnail_job_stays_silent()
    {
        var settings = TempFiles.NewPath();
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
                .Save(second);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(first);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => session.Thumbnails.TryGet(1, out _), 10000);
                    var next = window.OpenDocumentAsync(second);
                    ViewerTestHost.Until(() => next.IsCompleted, 10000);
                    next.GetAwaiter().GetResult();
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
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
            TempFiles.Delete(settings);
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
    public void Cancelled_continuous_clip_render_stays_silent()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var pane = Assert.IsType<Grid>(window.FindName("PrimaryPane"));
                    Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => TryPaneScroll(pane) is ScrollViewer found && found.Visibility == Visibility.Visible, 10000);
                    Menu(window, "Zoom in").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Menu(window, "Zoom in").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Menu(window, "Fit width").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    ViewerTestHost.Until(() => TryPaneScroll(pane) is ScrollViewer, 10000);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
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
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }

    private static ScrollViewer? TryPaneScroll(Grid pane)
    {
        foreach (UIElement child in pane.Children)
        {
            if (child is ScrollViewer scroll)
            {
                return scroll;
            }
        }

        return null;
    }

    private static MenuItem Menu(DependencyObject root, string header)
    {
        return FindMenu(root, header) ?? throw new InvalidOperationException(header);
    }

    private static MenuItem? FindMenu(DependencyObject root, string header)
    {
        if (root is MenuItem item && Equals(item.Header, header))
        {
            return item;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject node && FindMenu(node, header) is MenuItem found)
            {
                return found;
            }
        }

        return null;
    }
}
