using System.Windows;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class TextSelectionJoinTests
{
    [Fact]
    public void Same_line_fragments_with_a_small_gap_concatenate_without_a_space()
    {
        var fragments = new[]
        {
            Fragment("Hel", 10, 24),
            Fragment("lo", 35, 16)
        };

        var selected = TextSelection.Hit(fragments, new Point(0, 0), new Point(60, 30));
        Assert.Equal("Hello", selected.Text);
        Assert.Equal(2, selected.Bands.Count);
        Assert.Equal(fragments[0].Bounds, selected.Bands[0]);
        Assert.Equal(fragments[1].Bounds, selected.Bands[1]);
    }

    [Fact]
    public void Same_line_fragments_with_a_word_gap_insert_a_single_space()
    {
        var fragments = new[]
        {
            Fragment("Hello", 10, 40),
            Fragment("World", 60, 40)
        };

        var selected = TextSelection.Hit(fragments, new Point(0, 0), new Point(110, 30));
        Assert.Equal("Hello World", selected.Text);
        Assert.Equal(2, selected.Bands.Count);
        Assert.Equal(fragments[0].Bounds, selected.Bands[0]);
        Assert.Equal(fragments[1].Bounds, selected.Bands[1]);
    }

    [Fact]
    public void Fragments_on_a_new_line_insert_a_newline()
    {
        var fragments = new[]
        {
            Fragment("Hello", 10, 40),
            new PageFragment("Next", new Rect(10, 30, 32, 12), new Rect(10, 30, 32, 12), "Helvetica", 12)
        };

        var selected = TextSelection.Hit(fragments, new Point(0, 0), new Point(60, 50));
        Assert.Equal("Hello\nNext", selected.Text);
        Assert.Equal(2, selected.Bands.Count);
        Assert.Equal(fragments[0].Bounds, selected.Bands[0]);
        Assert.Equal(fragments[1].Bounds, selected.Bands[1]);
    }

    [Fact]
    public void Kerning_join_and_word_gap_can_appear_on_the_same_line()
    {
        var fragments = new[]
        {
            Fragment("Hel", 10, 24),
            Fragment("lo", 35, 16),
            Fragment("World", 61, 40)
        };

        var selected = TextSelection.Hit(fragments, new Point(0, 0), new Point(110, 30));
        Assert.Equal("Hello World", selected.Text);
        Assert.Equal(3, selected.Bands.Count);
        Assert.Equal(fragments[0].Bounds, selected.Bands[0]);
        Assert.Equal(fragments[1].Bounds, selected.Bands[1]);
        Assert.Equal(fragments[2].Bounds, selected.Bands[2]);
    }

    private static PageFragment Fragment(string text, double left, double width)
    {
        return new PageFragment(text, new Rect(left, 10, width, 12), new Rect(10, 10, 90, 12), "Helvetica", 12);
    }
}
