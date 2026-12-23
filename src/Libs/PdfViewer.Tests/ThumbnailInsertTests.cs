using System.Windows;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ThumbnailInsertTests
{
    [Fact]
    public void One_column_pointer_resolves_to_a_linear_insertion_index()
    {
        var layout = new ThumbnailLayout(1, 3, 96, 176, 16, 0, 0, 0);
        Assert.Equal(0, ThumbnailInsert.Index(layout, new Point(10, 10)));
        Assert.Equal(1, ThumbnailInsert.Index(layout, new Point(90, 10)));
        Assert.Equal(1, ThumbnailInsert.Index(layout, new Point(10, 202)));
        Assert.Equal(2, ThumbnailInsert.Index(layout, new Point(90, 202)));
        Assert.Equal(3, ThumbnailInsert.Index(layout, new Point(10, 600)));
    }

    [Fact]
    public void Multi_column_pointer_resolves_to_one_linear_insertion_index()
    {
        var layout = new ThumbnailLayout(2, 4, 96, 176, 16, 0, 0, 0);
        Assert.Equal(0, ThumbnailInsert.Index(layout, new Point(10, 10)));
        Assert.Equal(1, ThumbnailInsert.Index(layout, new Point(90, 10)));
        Assert.Equal(1, ThumbnailInsert.Index(layout, new Point(122, 10)));
        Assert.Equal(2, ThumbnailInsert.Index(layout, new Point(200, 10)));
        Assert.Equal(2, ThumbnailInsert.Index(layout, new Point(10, 202)));
        Assert.Equal(4, ThumbnailInsert.Index(layout, new Point(200, 202)));
    }

    [Fact]
    public void Insertion_bar_sits_in_the_matching_gap()
    {
        var one = new ThumbnailLayout(1, 3, 96, 176, 16, 0, 0, 0);
        var first = ThumbnailInsert.Bar(one, 0, 4);
        Assert.Equal(4, first.Width);
        Assert.Equal(176, first.Height);
        Assert.Equal(-10, first.X);
        var between = ThumbnailInsert.Bar(one, 1, 4);
        Assert.Equal(4, between.Width);
        Assert.Equal(-10, between.X);
        Assert.Equal(192, between.Y);

        var two = new ThumbnailLayout(2, 4, 96, 176, 16, 0, 0, 0);
        var column = ThumbnailInsert.Bar(two, 1, 4);
        Assert.Equal(4, column.Width);
        Assert.Equal(102, column.X);
        Assert.Equal(0, column.Y);
        var row = ThumbnailInsert.Bar(two, 2, 4);
        Assert.Equal(4, row.Height);
        Assert.Equal(208, row.Width);
        Assert.Equal(182, row.Y);
    }
}
