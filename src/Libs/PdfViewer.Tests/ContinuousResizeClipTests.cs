using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using Common.Core;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ContinuousResizeClipTests
{
    [Fact]
    public void One_resize_tick_starts_RenderVisibleClipsAsync_once_for_Root_Page_and_Scroll()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(306, 792), page => page.AddText("One", 36, 520, "Helvetica", 12))
                .AddPage(new PdfSize(306, 792), page => page.AddText("Two", 36, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);

                var onSize = typeof(DocumentPane).GetMethod(
                    "OnRootSizeChanged",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(onSize);
                var args = SizeArgs();
                var scroll = ContinuousScroll(pane);
                var before = RenderSource(pane);
                var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
                if (before is not null)
                {
                    seen.Add(before);
                }

                onSize.Invoke(pane, [pane.Root, args]);
                NoteRender(pane, seen);
                onSize.Invoke(pane, [pane.Page, args]);
                NoteRender(pane, seen);
                onSize.Invoke(pane, [scroll, args]);
                NoteRender(pane, seen);

                ViewerTestHost.Until(() =>
                {
                    NoteRender(pane, seen);
                    return RenderSource(pane) is not null
                        && !ReferenceEquals(RenderSource(pane), before)
                        && ContinuousPaneView.Visual(pane, 1)?.ClipImage is not null;
                });
                Assert.Equal(2, seen.Count);
                Assert.NotNull(ContinuousPaneView.Visual(pane, 1)?.ClipImage);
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
    public void Continuous_resize_still_renders_the_visible_clips()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(306, 792), page => page.AddText("One", 36, 520, "Helvetica", 12))
                .AddPage(new PdfSize(306, 792), page => page.AddText("Two", 36, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.NotNull(ContinuousPaneView.Visual(pane, 1)?.ClipImage);

                pane.Root.Measure(new Size(220, 280));
                pane.Root.Arrange(new Rect(0, 0, 220, 280));
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                ViewerTestHost.Until(() => ContinuousPaneView.Visual(pane, 1)?.ClipImage is not null);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.NotEmpty(ContinuousPaneView.VisibleClips(pane));
                Assert.NotNull(ContinuousPaneView.Visual(pane, 1)?.ClipImage);
                Assert.NotNull(ContinuousPaneView.Visual(pane, 1)?.Surface);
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
    public void Single_page_resize_still_reapplies_the_stored_position()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                var changes = 0;
                pane.ViewChanged += (_, _) => changes++;
                var before = pane.Read();
                pane.Root.Measure(new Size(220, 280));
                pane.Root.Arrange(new Rect(0, 0, 220, 280));
                pane.Page.Measure(new Size(220, 280));
                pane.Page.Arrange(new Rect(0, 0, 220, 280));
                pane.Root.UpdateLayout();
                Assert.True(changes > 0);
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(before.Page, pane.View.Position.Page);
                Assert.Equal(pane.Page.Zoom(), pane.View.Zoom);
                Assert.Equal(pane.Page.Center().X, pane.View.Center.X, 3);
                Assert.Equal(pane.Page.Center().Y, pane.View.Center.Y, 3);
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

    private static DocumentPane LaidOutPane()
    {
        var page = new SurfacePageView();
        var root = new Grid();
        root.Children.Add(page);
        root.Measure(new Size(400, 500));
        root.Arrange(new Rect(0, 0, 400, 500));
        page.Measure(new Size(400, 500));
        page.Arrange(new Rect(0, 0, 400, 500));
        var store = new UIPersistence(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json"));
        var pane = new DocumentPane(root, page, new DocumentViewPersistence(store, DocumentViewPersistence.Primary));
        root.Measure(new Size(400, 500));
        root.Arrange(new Rect(0, 0, 400, 500));
        return pane;
    }

    private static ScrollViewer ContinuousScroll(DocumentPane pane)
    {
        foreach (UIElement child in pane.Root.Children)
        {
            if (child is ScrollViewer scroll)
            {
                return scroll;
            }
        }

        throw new InvalidOperationException("The pane has no continuous view.");
    }

    private static object? RenderSource(DocumentPane pane)
    {
        return typeof(DocumentPane)
            .GetField("_render", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(pane);
    }

    private static void NoteRender(DocumentPane pane, HashSet<object> seen)
    {
        if (RenderSource(pane) is { } current)
        {
            seen.Add(current);
        }
    }

    private static SizeChangedEventArgs SizeArgs()
    {
        return (SizeChangedEventArgs)RuntimeHelpers.GetUninitializedObject(typeof(SizeChangedEventArgs));
    }
}
