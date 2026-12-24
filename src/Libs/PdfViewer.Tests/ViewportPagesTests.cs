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
        var clips = ViewportPages.Intersecting(pages, sizes, zoom: 1, gap: 8, offsetX: 0, offsetY: 0, new Size(400, 80));
        Assert.Contains(clips, clip => clip.Page == 1);
        Assert.Equal(1, clips[0].Page);
        Assert.Equal(0, clips[0].Bounds.X, 3);
        Assert.Equal(100, clips[0].Bounds.Width, 3);
        Assert.Equal(150, ViewportPages.PageLeft(100, 400), 3);
        Assert.Equal(0, ViewportPages.PageLeft(500, 400), 3);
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
        Assert.Equal(240, ViewportPages.OffsetOf(pages, sizes, 1, 240, 1, 8), 3);
        Assert.Equal(-5, ViewportPages.OffsetOf(pages, sizes, 1, -5, 1, 8), 3);
        var pastBottom = ViewportPages.Anchor(pages, sizes, 204, 1, 8);
        Assert.Equal(2, pastBottom.Page);
        Assert.Equal(-4, pastBottom.Offset, 3);
    }

    [Fact]
    public void Horizontal_rule_centers_a_narrow_page_and_keeps_a_wide_page_local_offset()
    {
        Assert.Equal(150, ViewportPages.PageLeft(100, 400), 3);
        Assert.Equal(0, ViewportPages.PageLeft(500, 400), 3);
        Assert.Equal(50, ViewportPages.CenterX(0, 100, 400, 1), 3);
        Assert.Equal(50, ViewportPages.CenterX(80, 100, 400, 1), 3);
        Assert.Equal(230, ViewportPages.CenterX(230, 500, 400, 1), 3);
        Assert.Equal(240, ViewportPages.LocalHorizontal(40, 500, 400, 1), 3);
        Assert.Equal(50, ViewportPages.LocalHorizontal(40, 100, 400, 1), 3);
        Assert.Equal(30, ViewportPages.ViewHorizontal(230, 500, 400, 1), 3);
        Assert.Equal(0, ViewportPages.ViewHorizontal(50, 100, 400, 1), 3);
    }
}
