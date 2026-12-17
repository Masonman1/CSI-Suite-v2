using System.Windows;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PageRasterCacheTests
{
    [Fact]
    public void Store_hits_the_same_page_and_quantized_zoom()
    {
        var cache = new PageRasterCache();
        var raster = new PageRaster(null, new Rect(0, 0, 40, 30), 2);
        cache.Store(1, 2, raster);

        Assert.Equal(PageRasterCache.Quantize(2), PageRasterCache.Quantize(2 + 1e-7));
        Assert.True(cache.TryGet(1, 2 + 1e-7, out var hit));
        Assert.Equal(2d, hit.Zoom);
        Assert.Equal(raster.Clip, hit.Clip);
        Assert.False(cache.TryGet(2, 2, out _));
        Assert.False(cache.TryGet(1, 2.01, out _));

        cache.Clear();
        Assert.False(cache.TryGet(1, 2, out _));
    }

    [Fact]
    public void Later_store_replaces_the_quantized_entry()
    {
        var cache = new PageRasterCache();
        cache.Store(3, 1.5, new PageRaster(null, new Rect(0, 0, 1, 1), 1.5));
        cache.Store(3, 1.5 + 1e-7, new PageRaster(null, new Rect(2, 2, 4, 4), 1.5 + 1e-7));

        Assert.True(cache.TryGet(3, 1.5, out var hit));
        Assert.Equal(new Rect(2, 2, 4, 4), hit.Clip);
    }
}
