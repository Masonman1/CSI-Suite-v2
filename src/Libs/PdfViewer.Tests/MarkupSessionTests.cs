using System.Windows;
using System.Windows.Media;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupSessionTests
{
    private static readonly Size Page = new(100, 100);
    private static readonly Color Red = Colors.Red;

    [Fact]
    public void Drag_creates_a_line_in_either_direction()
    {
        var forward = Draw(MarkupKind.Line, new Point(20, 30), new Point(60, 70));
        Assert.Equal(MarkupKind.Line, forward.Kind);
        Assert.Equal(new Point(20, 30), forward.Start);
        Assert.Equal(new Point(60, 70), forward.End);
        Assert.Equal(Red, forward.Color);
        Assert.Equal(2d, forward.Thickness);

        var backward = Draw(MarkupKind.Line, new Point(60, 70), new Point(20, 30));
        Assert.Equal(new Point(60, 70), backward.Start);
        Assert.Equal(new Point(20, 30), backward.End);
    }

    [Fact]
    public void Drag_creates_a_rectangle_in_either_direction()
    {
        var forward = Draw(MarkupKind.Rectangle, new Point(20, 30), new Point(60, 70));
        var backward = Draw(MarkupKind.Rectangle, new Point(60, 70), new Point(20, 30));
        Assert.Equal(MarkupKind.Rectangle, forward.Kind);
        Assert.Equal(new Point(20, 30), forward.Start);
        Assert.Equal(new Point(60, 70), forward.End);
        Assert.Equal(forward.Start, backward.Start);
        Assert.Equal(forward.End, backward.End);
    }

    [Fact]
    public void Drag_clamps_to_the_page()
    {
        var markup = Draw(MarkupKind.Line, new Point(-10, 20), new Point(150, 80));
        Assert.Equal(new Point(0, 20), markup.Start);
        Assert.Equal(new Point(100, 80), markup.End);
    }

    [Fact]
    public void Tiny_drag_is_discarded()
    {
        var session = new MarkupSession();
        session.Press(new Point(5, 5), Page);
        session.Move(new Point(5.2, 5.4), Page);
        Assert.Null(session.Release(MarkupKind.Line, 1, Red, 2));

        session.Press(new Point(10, 10), Page);
        session.Move(new Point(10.4, 40), Page);
        Assert.Null(session.Release(MarkupKind.Rectangle, 1, Red, 2));
    }

    private static PdfMarkup Draw(MarkupKind kind, Point start, Point end)
    {
        var session = new MarkupSession();
        session.Press(start, Page);
        session.Move(end, Page);
        return Assert.IsType<PdfMarkup>(session.Release(kind, 1, Red, 2));
    }
}
