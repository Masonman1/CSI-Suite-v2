using System.Diagnostics;
using System.IO;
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
        var pdf = File.ReadAllBytes(ViewerTestHost.SamplePath);
        var png = client.Render(pdf, 1, CancellationToken.None);
        ViewerTestHost.RunSta(() =>
        {
            var expected = PageBitmap.Render(pdf, 1, BitmapDpi.Thumbnail).Image;
            using var stream = new MemoryStream(png);
            var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            Assert.Equal(expected.PixelWidth, decoder.Frames[0].PixelWidth);
            Assert.Equal(expected.PixelHeight, decoder.Frames[0].PixelHeight);
        });
    }

    [Fact]
    public void Invalid_pdf_bytes_fail_with_the_child_error()
    {
        var client = new ThumbnailRendererClient();
        var error = Assert.Throws<InvalidOperationException>(
            () => client.Render([1, 2, 3, 4], 1, CancellationToken.None));
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }

    [Fact]
    public void Bad_page_number_fails_with_the_child_error()
    {
        var client = new ThumbnailRendererClient();
        var pdf = File.ReadAllBytes(ViewerTestHost.SamplePath);
        var error = Assert.Throws<InvalidOperationException>(
            () => client.Render(pdf, 0, CancellationToken.None));
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }

    [Fact]
    public void Cancel_kills_the_child_while_it_is_reading_the_pdf()
    {
        using var cancel = new CancellationTokenSource();
        var client = new ThumbnailRendererClient();
        var pdf = new byte[32 * 1024 * 1024];
        var work = Task.Run(() => client.Render(pdf, 1, cancel.Token));
        var spin = new SpinWait();
        while (Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length == 0 && !work.IsCompleted)
        {
            spin.SpinOnce();
        }

        cancel.Cancel();
        var error = Assert.Throws<OperationCanceledException>(() => work.GetAwaiter().GetResult());
        Assert.Equal(cancel.Token, error.CancellationToken);
        while (Process.GetProcessesByName("PdfViewer.ThumbnailRenderer").Length > 0)
        {
            spin.SpinOnce();
        }

        Assert.Empty(Process.GetProcessesByName("PdfViewer.ThumbnailRenderer"));
    }
}
