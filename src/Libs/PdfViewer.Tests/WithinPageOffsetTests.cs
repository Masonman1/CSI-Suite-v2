using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class WithinPageOffsetTests
{
    [Fact]
    public void Clamp_keeps_an_offset_inside_the_page()
    {
        Assert.Equal(0, WithinPageOffset.Clamp(0, 200), 3);
        Assert.Equal(40, WithinPageOffset.Clamp(40, 200), 3);
        Assert.Equal(200, WithinPageOffset.Clamp(200, 200), 3);
    }

    [Fact]
    public void Clamp_holds_a_negative_offset_at_the_top_and_a_past_bottom_offset_at_the_bottom()
    {
        Assert.Equal(0, WithinPageOffset.Clamp(-12, 200), 3);
        Assert.Equal(200, WithinPageOffset.Clamp(240, 200), 3);
        Assert.Equal(200, WithinPageOffset.Clamp(200.5, 200), 3);
    }
}
