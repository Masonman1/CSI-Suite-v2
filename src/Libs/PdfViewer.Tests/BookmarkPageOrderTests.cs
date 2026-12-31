using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class BookmarkPageOrderTests
{
    [Fact]
    public void Nested_walk_flags_a_lower_child_and_a_parent_below_the_previous_deep_child()
    {
        var later = new PdfBookmark("Later", 3, []);
        var lowChild = new PdfBookmark("LowChild", 4, []);
        var highChild = new PdfBookmark("HighChild", 8, []);
        var parent = new PdfBookmark("Parent", 5, [highChild, lowChild]);
        var untitled = new PdfBookmark("NoPage", null, []);
        var roots = new PdfBookmark[]
        {
            new("Cover", 1, []),
            untitled,
            parent,
            later
        };

        var flagged = BookmarkPageOrder.OutOfOrder(roots);
        Assert.Contains(lowChild, flagged);
        Assert.Contains(later, flagged);
        Assert.DoesNotContain(untitled, flagged);
        Assert.DoesNotContain(parent, flagged);
        Assert.DoesNotContain(highChild, flagged);
        Assert.Equal(2, flagged.Count);
    }

    [Fact]
    public void Missing_pages_do_not_update_the_last_seen_page_and_are_never_flagged()
    {
        var missing = new PdfBookmark("Gap", null, []);
        var lower = new PdfBookmark("Lower", 2, []);
        var roots = new PdfBookmark[]
        {
            new("First", 5, []),
            missing,
            lower
        };

        var flagged = BookmarkPageOrder.OutOfOrder(roots);
        Assert.DoesNotContain(missing, flagged);
        Assert.Contains(lower, flagged);
        Assert.Single(flagged);
    }

    [Fact]
    public void Equal_page_numbers_stay_in_order()
    {
        var second = new PdfBookmark("Second", 4, []);
        var roots = new PdfBookmark[]
        {
            new("First", 4, []),
            second
        };

        Assert.Empty(BookmarkPageOrder.OutOfOrder(roots));
        Assert.DoesNotContain(second, BookmarkPageOrder.OutOfOrder(roots));
    }
}
