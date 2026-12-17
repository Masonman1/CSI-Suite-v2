using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class CapPixelsPerPointTests
{
    [Fact]
    public void Small_page_keeps_the_requested_zoom()
    {
        Assert.Equal(2d, CapPixelsPerPoint.Zoom(2, 96, 96));
        Assert.Equal(8d, CapPixelsPerPoint.Zoom(8, 96, 96));
    }

    [Fact]
    public void Longest_edge_stays_within_4096()
    {
        var zoom = CapPixelsPerPoint.Zoom(1, 10000, 100);
        var width = 10000d * zoom;
        var height = 100d * zoom;
        Assert.InRange(width, CapPixelsPerPoint.MaxEdge - 0.001, CapPixelsPerPoint.MaxEdge);
        Assert.True(height < CapPixelsPerPoint.MaxEdge);
        Assert.True(width * height < CapPixelsPerPoint.MaxPixels);
    }

    [Fact]
    public void Pixel_count_stays_within_8_million()
    {
        var zoom = CapPixelsPerPoint.Zoom(1, 10000, 10000);
        var edge = 10000d * zoom;
        var pixels = edge * edge;
        Assert.True(edge <= CapPixelsPerPoint.MaxEdge);
        Assert.InRange(pixels, CapPixelsPerPoint.MaxPixels * 0.999, CapPixelsPerPoint.MaxPixels + 1d);
    }

    [Fact]
    public void Square_page_uses_the_tighter_pixel_budget()
    {
        var zoom = CapPixelsPerPoint.Zoom(4, 800, 800);
        var edge = 800d * zoom;
        Assert.True(zoom < 4d);
        Assert.True(edge <= CapPixelsPerPoint.MaxEdge);
        Assert.InRange(edge * edge, CapPixelsPerPoint.MaxPixels * 0.999, CapPixelsPerPoint.MaxPixels + 1d);
    }

    [Fact]
    public void Non_positive_input_does_not_invent_a_scale()
    {
        Assert.Equal(2d, CapPixelsPerPoint.Zoom(2, 0, 96));
        Assert.Equal(0d, CapPixelsPerPoint.Zoom(0, 96, 96));
        Assert.Equal(0d, CapPixelsPerPoint.Zoom(-1, 96, 96));
    }
}
