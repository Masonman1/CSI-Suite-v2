using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PageMovePlacementTests
{
    [Fact]
    public void Before_and_after_convert_to_the_existing_insertion_slots()
    {
        Assert.True(PageMovePlacement.TryResolve(1, MovePagePlacement.After, "3", 4, out var source, out var insertion, out var error));
        Assert.Equal(0, source);
        Assert.Equal(3, insertion);
        Assert.Equal(string.Empty, error);

        Assert.True(PageMovePlacement.TryResolve(4, MovePagePlacement.Before, "2", 4, out source, out insertion, out error));
        Assert.Equal(3, source);
        Assert.Equal(1, insertion);

        Assert.True(PageMovePlacement.TryResolve(1, MovePagePlacement.Before, "4", 4, out source, out insertion, out error));
        Assert.Equal(0, source);
        Assert.Equal(3, insertion);

        Assert.True(PageMovePlacement.TryResolve(4, MovePagePlacement.After, "1", 4, out source, out insertion, out error));
        Assert.Equal(3, source);
        Assert.Equal(1, insertion);
    }

    [Fact]
    public void Forward_move_uses_the_slot_after_the_target_and_backward_move_uses_the_target_slot()
    {
        var order = new PageOrder();
        order.Reset(4);

        Assert.True(PageMovePlacement.TryResolve(1, MovePagePlacement.After, "3", 4, out var source, out var insertion, out _));
        Assert.True(order.Move(source, insertion));
        Assert.Equal(new[] { 2, 3, 1, 4 }, Identities(order));

        order.Reset(4);
        Assert.True(PageMovePlacement.TryResolve(4, MovePagePlacement.Before, "2", 4, out source, out insertion, out _));
        Assert.True(order.Move(source, insertion));
        Assert.Equal(new[] { 1, 4, 2, 3 }, Identities(order));

        order.Reset(4);
        Assert.True(PageMovePlacement.TryResolve(1, MovePagePlacement.After, "4", 4, out source, out insertion, out _));
        Assert.True(order.Move(source, insertion));
        Assert.Equal(new[] { 2, 3, 4, 1 }, Identities(order));

        order.Reset(4);
        Assert.True(PageMovePlacement.TryResolve(4, MovePagePlacement.Before, "1", 4, out source, out insertion, out _));
        Assert.True(order.Move(source, insertion));
        Assert.Equal(new[] { 4, 1, 2, 3 }, Identities(order));
    }

    [Theory]
    [InlineData(null, "2", PageMovePlacement.NoPageMessage)]
    [InlineData(2, "x", PageMovePlacement.NotNumericMessage)]
    [InlineData(2, "0", "Enter a page from 1 to 4.")]
    [InlineData(2, "5", "Enter a page from 1 to 4.")]
    [InlineData(2, "2", PageMovePlacement.SamePageMessage)]
    [InlineData(2, "3", PageMovePlacement.NoOpMessage)]
    public void Invalid_input_is_rejected_with_a_clear_message(int? source, string text, string expected)
    {
        var placement = source == 2 && text == "3" ? MovePagePlacement.Before : MovePagePlacement.After;
        Assert.False(PageMovePlacement.TryResolve(source, placement, text, 4, out _, out _, out var error));
        Assert.Equal(expected, error);
    }

    [Fact]
    public void Already_immediately_after_the_target_is_a_no_op()
    {
        Assert.False(PageMovePlacement.TryResolve(3, MovePagePlacement.After, "2", 4, out _, out _, out var error));
        Assert.Equal(PageMovePlacement.NoOpMessage, error);
    }

    private static int[] Identities(PageOrder order)
    {
        var identities = new int[order.Count];
        for (var index = 0; index < order.Count; index++)
        {
            identities[index] = order.IdentityAt(index);
        }

        return identities;
    }
}
