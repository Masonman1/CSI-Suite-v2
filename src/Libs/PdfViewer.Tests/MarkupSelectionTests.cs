using System.Windows;
using System.Windows.Media;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupSelectionTests
{
    private static readonly PdfMarkup Line = new(MarkupKind.Line, 1, new Point(0, 0), new Point(10, 0), Colors.Black, 2, PdfMarkup.MaximumOpacity);
    private static readonly PdfMarkup Other = new(MarkupKind.Line, 1, new Point(0, 20), new Point(10, 20), Colors.Blue, 2, PdfMarkup.MaximumOpacity);

    [Fact]
    public void Click_replaces_ctrl_toggles_and_an_empty_click_clears()
    {
        var selection = new MarkupSelection();
        var markups = new[] { Line, Other };

        selection.Click(new Point(5, 0), markups, extend: false);
        Assert.Same(Line, Assert.Single(selection.Items));

        selection.Click(new Point(5, 20), markups, extend: true);
        Assert.Equal(2, selection.Items.Count);
        Assert.Contains(Line, selection.Items);
        Assert.Contains(Other, selection.Items);

        selection.Click(new Point(5, 0), markups, extend: true);
        Assert.Same(Other, Assert.Single(selection.Items));

        selection.Click(new Point(80, 80), markups, extend: true);
        Assert.Empty(selection.Items);
    }

    [Fact]
    public void Selection_rectangle_replaces_and_extend_adds()
    {
        var selection = new MarkupSelection();
        var markups = new[] { Line, Other };

        selection.Rectangle(new Rect(0, -2, 10, 6), markups, extend: false);
        Assert.Same(Line, Assert.Single(selection.Items));

        selection.Rectangle(new Rect(0, 18, 10, 6), markups, extend: true);
        Assert.Equal(2, selection.Items.Count);

        selection.Rectangle(new Rect(0, 18, 10, 6), markups, extend: false);
        Assert.Same(Other, Assert.Single(selection.Items));

        selection.Clear();
        Assert.Empty(selection.Items);
    }
}
