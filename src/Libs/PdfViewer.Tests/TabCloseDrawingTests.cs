using System.IO;
using System.Windows.Media;
using PdfLibrary.Builder;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class TabCloseDrawingTests
{
    [Fact]
    public void Closing_the_showing_tab_keeps_the_remaining_valid_drawing_without_rerender()
    {
        WithTwoTabs((pane, first, second, held, drawing) =>
        {
            var renders = 0;
            held.Rendered += (_, _) => renders++;
            pane.Select(second);
            ViewerTestHost.Await(pane.Ready);
            Assert.Same(second, pane.Session);
            Assert.True(held.IsRendered);
            Assert.Same(held, first.Pages[1]);
            Assert.Same(drawing, held.Content.Children[0]);

            DocumentPaneTabs.CloseTab(pane, second);

            Assert.Same(first, pane.Session);
            Assert.Equal(1, pane.TabCount());
            Assert.True(held.IsRendered);
            Assert.True(first.Pages.ContainsKey(1));
            Assert.Same(held, first.Pages[1]);
            Assert.Same(drawing, first.Pages[1].Content.Children[0]);
            Assert.Equal(0, renders);
            ViewerTestHost.Await(pane.Ready);
            Assert.Same(first, pane.Session);
            Assert.True(held.IsRendered);
            Assert.Same(drawing, first.Pages[1].Content.Children[0]);
            Assert.Equal(0, renders);
        });
    }

    [Fact]
    public void Closing_the_showing_tab_rerenders_the_remaining_page_when_its_drawing_is_invalid()
    {
        WithTwoTabs((pane, first, second, held, drawing) =>
        {
            pane.Select(second);
            ViewerTestHost.Await(pane.Ready);
            first.Abandon(1);
            for (var page = 2; page <= 12; page++)
            {
                ViewerTestHost.Await(first.EnsureRenderedAsync(page));
            }

            Assert.False(first.Pages.ContainsKey(1));

            DocumentPaneTabs.CloseTab(pane, second);
            ViewerTestHost.Await(pane.Ready);

            Assert.Same(first, pane.Session);
            Assert.Equal(1, pane.TabCount());
            Assert.True(first.Pages.ContainsKey(1));
            Assert.True(first.Pages[1].IsRendered);
            Assert.NotEmpty(first.Pages[1].Content.Children);
            Assert.NotSame(held, first.Pages[1]);
            Assert.NotSame(drawing, first.Pages[1].Content.Children[0]);
        });
    }

    private static void WithTwoTabs(Action<DocumentPane, DocumentSession, DocumentSession, PageSurface, Drawing> body)
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var firstBuilder = PdfDocumentBuilder.Create();
            firstBuilder.AddPage(page => page.AddText("Keep", 72, 520, "Helvetica", 12));
            for (var page = 2; page <= 12; page++)
            {
                firstBuilder.AddPage(content => content.AddText("Keep", 72, 520, "Helvetica", 12));
            }

            firstBuilder.Save(firstPath);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Close", 72, 520, "Helvetica", 12))
                .Save(secondPath);
            ViewerTestHost.RunSta(() =>
            {
                using var first = new DocumentSession();
                using var second = new DocumentSession();
                ViewerTestHost.Open(first, firstPath);
                ViewerTestHost.Open(second, secondPath);
                var pane = DocumentPaneTabs.LaidOutPane();
                pane.AddTab(first);
                pane.AddTab(second);
                pane.Show(first, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                var held = first.Pages[1];
                var drawing = held.Content.Children[0];
                Assert.True(held.IsRendered);
                body(pane, first, second, held, drawing);
            });
        }
        finally
        {
            if (File.Exists(firstPath))
            {
                File.Delete(firstPath);
            }

            if (File.Exists(secondPath))
            {
                File.Delete(secondPath);
            }
        }
    }
}
