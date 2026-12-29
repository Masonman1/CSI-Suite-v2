using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class CursorTests
{
    [Fact]
    public void Tools_declare_the_cursor_they_want()
    {
        var storePath = Path.Combine(Path.GetTempPath(), "csi-cursor-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            ViewerTestHost.RunSta(() =>
            {
                var layer = new MarkupLayer();
                var preview = new DrawingGroup();
                Assert.Same(Cursors.Arrow, new SurfacePointerTool().Cursor);
                Assert.Same(Cursors.Arrow, SurfacePointerTool.Declared);
                Assert.Same(Cursors.Hand, HandTool.Cursor);
                Assert.Same(Cursors.IBeam, TextSelectTool.Cursor);
                Assert.NotSame(Cursors.Cross, ZoomTool.Matching(ModifierKeys.None));
                Assert.NotSame(Cursors.Arrow, ZoomTool.Matching(ModifierKeys.None));
                Assert.NotSame(Cursors.Hand, ZoomTool.Matching(ModifierKeys.None));
                Assert.NotSame(Cursors.IBeam, ZoomTool.Matching(ModifierKeys.None));
                Assert.Same(Cursors.Cross, new RectangleTool(layer, preview, Defaults(storePath, SurfaceToolKind.Rectangle)).Cursor);
                Assert.Same(Cursors.Cross, new LineTool(layer, preview, Defaults(storePath, SurfaceToolKind.Line)).Cursor);
                Assert.Same(Cursors.Cross, new ArrowTool(layer, preview, Defaults(storePath, SurfaceToolKind.Arrow)).Cursor);
                Assert.Same(Cursors.Cross, new CloudTool(layer, preview, Defaults(storePath, SurfaceToolKind.Cloud)).Cursor);
                Assert.Same(Cursors.Cross, new TextBoxTool(layer, preview, Defaults(storePath, SurfaceToolKind.TextBox)).Cursor);
                Assert.Same(Cursors.Cross, new TypewriterTool(layer, preview, Defaults(storePath, SurfaceToolKind.Typewriter)).Cursor);
                Assert.Same(Cursors.Cross, new CalloutTool(layer, preview, Defaults(storePath, SurfaceToolKind.Callout)).Cursor);
                Assert.Same(Cursors.Cross, new StampTool(layer, preview, null).Cursor);
                Assert.Same(Cursors.Cross, new HighlightTool(layer, preview, Defaults(storePath, SurfaceToolKind.Highlight), []).Cursor);
                Assert.Same(Cursors.Cross, new StrikeThroughTool(layer, preview, Defaults(storePath, SurfaceToolKind.StrikeThrough), []).Cursor);
            });
        }
        finally
        {
            var folder = Path.GetDirectoryName(storePath);
            if (folder is not null && Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public void Page_view_applies_the_declared_tool_cursor()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-cursor-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var view = new SurfacePageView();
                view.Show(surface);
                Assert.Same(Cursors.Cross, view.Cursor);

                view.SetSelect(true);
                Assert.Same(SurfacePointerTool.Declared, view.Cursor);

                surface.Attach(new SurfacePointerTool());
                Assert.Same(new SurfacePointerTool().Cursor, view.Cursor);

                view.SetSelect(false);
                surface.Attach(new RectangleTool(surface.Layer, surface.Overlay, Defaults(storePath, SurfaceToolKind.Rectangle)));
                Assert.Same(Cursors.Cross, view.Cursor);

                view.SetHand(true);
                Assert.Same(HandTool.Cursor, view.Cursor);
                view.SetHand(false);

                view.SetTextSelect(true);
                Assert.Same(TextSelectTool.Cursor, view.Cursor);
                view.SetTextSelect(false);

                view.SetZoomTool(true);
                Assert.Same(ZoomTool.Matching(ModifierKeys.None), view.Cursor);
                Assert.NotSame(Cursors.Cross, view.Cursor);
                view.SetZoomTool(false);
                Assert.Same(Cursors.Cross, view.Cursor);

                view.SetSpace(true);
                Assert.Same(HandTool.Cursor, view.Cursor);
                view.SetSpace(false);
                Assert.Same(Cursors.Cross, view.Cursor);

                view.SetHand(true);
                view.Press(new Point(10, 12), 1);
                Assert.Same(HandTool.Cursor, view.Cursor);
                view.Release(new Point(10, 12));
                view.SetHand(false);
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

    private static SurfaceToolDefaults Defaults(string path, SurfaceToolKind kind)
    {
        return SurfaceToolDefaults.OpenAsync(new UIPersistence(path), kind).GetAwaiter().GetResult();
    }
}
