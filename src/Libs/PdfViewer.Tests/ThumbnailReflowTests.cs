using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ThumbnailReflowTests
{
    [Fact]
    public void Narrow_width_uses_one_column()
    {
        Assert.Equal(1, ThumbnailReflow.Columns(96, 96, 3));
        Assert.Equal(1, ThumbnailReflow.Columns(191, 96, 3));
        Assert.Equal(1, ThumbnailReflow.Columns(40, 96, 3));
    }

    [Fact]
    public void Wider_width_uses_two_columns()
    {
        Assert.Equal(2, ThumbnailReflow.Columns(192, 96, 3));
        Assert.Equal(2, ThumbnailReflow.Columns(287, 96, 3));
    }

    [Fact]
    public void Wide_enough_width_uses_three_columns_and_does_not_grow_further()
    {
        Assert.Equal(3, ThumbnailReflow.Columns(288, 96, 3));
        Assert.Equal(3, ThumbnailReflow.Columns(480, 96, 3));
    }
}
