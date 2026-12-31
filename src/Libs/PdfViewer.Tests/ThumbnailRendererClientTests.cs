using System.IO;
using System.IO.Pipes;
using System.Windows.Media.Imaging;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ThumbnailRendererClientTests
{
    [Fact]
    public void Page_one_of_sample_pdf_matches_in_process_thumbnail_pixel_size()
    {
        var client = new ThumbnailRendererClient();
        var png = client.Render(ViewerTestHost.SamplePath, 1, CancellationToken.None);
        ViewerTestHost.RunSta(() =>
        {
            var pdf = File.ReadAllBytes(ViewerTestHost.SamplePath);
            var expected = PageBitmap.Render(pdf, 1, BitmapDpi.Thumbnail).Image;
            using var stream = new MemoryStream(png);
            var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            Assert.Equal(expected.PixelWidth, decoder.Frames[0].PixelWidth);
            Assert.Equal(expected.PixelHeight, decoder.Frames[0].PixelHeight);
        });
    }

    [Fact]
    public void Missing_file_fails_with_the_child_error()
    {
        var client = new ThumbnailRendererClient();
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var error = Assert.Throws<InvalidOperationException>(
            () => client.Render(missing, 1, CancellationToken.None));
        Assert.Contains(missing, error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Bad_page_number_fails_with_the_child_error()
    {
        var client = new ThumbnailRendererClient();
        var error = Assert.Throws<InvalidOperationException>(
            () => client.Render(ViewerTestHost.SamplePath, 0, CancellationToken.None));
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }

    [Fact]
    public void Cancel_kills_the_child_while_it_is_reading_the_pdf()
    {
        var pipeName = "csi-thumb-" + Guid.NewGuid().ToString("N");
        using var server = new NamedPipeServerStream(pipeName, PipeDirection.Out, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        using var cancel = new CancellationTokenSource();
        var client = new ThumbnailRendererClient();
        var path = @"\\.\pipe\" + pipeName;
        var work = Task.Run(() => client.Render(path, 1, cancel.Token));
        server.WaitForConnection();
        cancel.Cancel();
        var error = Assert.Throws<OperationCanceledException>(() => work.GetAwaiter().GetResult());
        Assert.Equal(cancel.Token, error.CancellationToken);
        Assert.Empty(System.Diagnostics.Process.GetProcessesByName("PdfViewer.ThumbnailRenderer"));
    }
}
