using System.Windows;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ViewportPagesTests
{
    [Fact]
    public void Intersecting_returns_only_pages_that_overlap_the_viewport()
    {
        var pages = new[] { 1, 2, 3 };
        var sizes = new[] { new Size(100, 200), new Size(100, 200), new Size(100, 200) };
        var clips = ViewportPages.Intersecting(pages, sizes, zoom: 1, gap: 8, offsetX: 0, offsetY: 180, new Size(100, 80));
        Assert.Equal(2, clips.Count);
        Assert.Equal(1, clips[0].Page);
        Assert.Equal(2, clips[1].Page);
        Assert.Equal(180, clips[0].Bounds.Y, 3);
        Assert.Equal(20, clips[0].Bounds.Height, 3);
        Assert.Equal(0, clips[1].Bounds.Y, 3);
    }

    [Fact]
    public void Intersecting_centers_a_page_narrower_than_the_viewport()
    {
        var pages = new[] { 1, 2 };
        var sizes = new[] { new Size(100, 200), new Size(500, 200) };
        var clips = ViewportPages.Intersecting(pages, sizes, zoom: 1, gap: 8, offsetX: 180, offsetY: 0, new Size(400, 80));
        Assert.Contains(clips, clip => clip.Page == 1);
        Assert.Equal(0, clips[0].Bounds.X, 3);
        Assert.Equal(100, clips[0].Bounds.Width, 3);
    }

    [Fact]
    public void Offset_of_a_page_is_the_start_of_that_page()
    {
        var pages = new[] { 1, 2, 3 };
        var sizes = new[] { new Size(100, 200), new Size(100, 150), new Size(100, 180) };
        Assert.Equal(0, ViewportPages.OffsetOf(pages, sizes, 1, 0, 1, 8));
        Assert.Equal(208, ViewportPages.OffsetOf(pages, sizes, 2, 0, 1, 8));
        Assert.Equal(366, ViewportPages.OffsetOf(pages, sizes, 3, 0, 1, 8));
        var anchor = ViewportPages.Anchor(pages, sizes, 220, 1, 8);
        Assert.Equal(2, anchor.Page);
        Assert.Equal(12, anchor.Offset, 3);
    }

    [Fact]
    public void Visible_center_x_uses_the_page_center_when_content_is_narrower_than_the_viewport()
    {
        var sizes = new[] { new Size(100, 200), new Size(80, 200) };
        Assert.Equal(100, ViewportPages.ContentWidth(sizes, 1), 3);
        Assert.Equal(50, ViewportPages.VisibleCenterX(0, 400, 100, 1, 100), 3);
        Assert.Equal(80, ViewportPages.VisibleCenterX(30, 100, 200, 1, 200), 3);
    }

    [Fact]
    public void Visible_center_x_converts_a_narrow_page_into_that_page_coordinates()
    {
        var sizes = new[] { new Size(100, 200), new Size(80, 200) };
        Assert.Equal(100, ViewportPages.ContentWidth(sizes, 1), 3);
        Assert.Equal(10, ViewportPages.PageLeft(80, 100), 3);
        Assert.Equal(0, ViewportPages.PageLeft(100, 100), 3);
        Assert.Equal(40, ViewportPages.VisibleCenterX(0, 400, 100, 1, 80), 3);
        Assert.Equal(20, ViewportPages.VisibleCenterX(30, 100, 200, 1, 80), 3);
    }
}
