using System.IO;
using PdfLibrary.Builder;
using Xunit;

namespace PdfViewer.Tests;

public sealed class DocumentDirtyTests
{
    [Fact]
    public void Load_starts_clean_and_save_clears_dirty()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.False(session.IsDirty);
                session.MarkDirty();
                Assert.True(session.IsDirty);
                ViewerTestHost.Await(session.SaveAsync());
                Assert.False(session.IsDirty);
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
