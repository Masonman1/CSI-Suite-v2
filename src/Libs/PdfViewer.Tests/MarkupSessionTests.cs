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
        Assert.Equal(PdfMarkup.MaximumOpacity, forward.Opacity);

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
        Assert.Null(session.Release(MarkupKind.Line, 1, Red, 2, PdfMarkup.MaximumOpacity));

        session.Press(new Point(10, 10), Page);
        session.Move(new Point(10.4, 40), Page);
        Assert.Null(session.Release(MarkupKind.Rectangle, 1, Red, 2, PdfMarkup.MaximumOpacity));
    }

    [Fact]
    public void Line_hit_uses_page_distance_to_the_segment()
    {
        var thin = new PdfMarkup(MarkupKind.Line, 1, new Point(0, 0), new Point(10, 0), Red, 2, PdfMarkup.MaximumOpacity);
        Assert.True(MarkupSession.Hits(thin, new Point(5, 0)));
        Assert.True(MarkupSession.Hits(thin, new Point(5, MarkupSession.HitSlop)));
        Assert.False(MarkupSession.Hits(thin, new Point(5, MarkupSession.HitSlop + 0.2)));
        Assert.True(MarkupSession.Hits(thin, new Point(0, 0)));
        Assert.True(MarkupSession.Hits(thin, new Point(10, 0)));
        Assert.False(MarkupSession.Hits(thin, new Point(-4, 0)));
        Assert.False(MarkupSession.Hits(thin, new Point(14, 0)));

        var thick = new PdfMarkup(MarkupKind.Line, 1, new Point(0, 0), new Point(10, 0), Red, 20, PdfMarkup.MaximumOpacity);
        Assert.True(MarkupSession.Hits(thick, new Point(5, 10)));
        Assert.False(MarkupSession.Hits(thick, new Point(5, 10.2)));
    }

    [Fact]
    public void Rectangle_hit_uses_the_bounds()
    {
        var rectangle = new PdfMarkup(MarkupKind.Rectangle, 1, new Point(10, 10), new Point(40, 30), Red, 2, PdfMarkup.MaximumOpacity);
        Assert.True(MarkupSession.Hits(rectangle, new Point(10, 10)));
        Assert.True(MarkupSession.Hits(rectangle, new Point(39, 29)));
        Assert.False(MarkupSession.Hits(rectangle, new Point(40, 30)));
        Assert.True(MarkupSession.Hits(rectangle, new Point(25, 20)));
        Assert.False(MarkupSession.Hits(rectangle, new Point(9.9, 20)));
        Assert.False(MarkupSession.Hits(rectangle, new Point(25, 30.1)));
    }

    [Fact]
    public void Selection_rectangle_uses_the_same_hit_tests()
    {
        var line = new PdfMarkup(MarkupKind.Line, 1, new Point(0, 0), new Point(10, 0), Red, 2, PdfMarkup.MaximumOpacity);
        Assert.True(MarkupSession.Hits(line, new Rect(2, 2, 6, 3)));
        Assert.False(MarkupSession.Hits(line, new Rect(2, 4, 6, 5)));

        var rectangle = new PdfMarkup(MarkupKind.Rectangle, 1, new Point(10, 10), new Point(40, 30), Red, 2, PdfMarkup.MaximumOpacity);
        Assert.True(MarkupSession.Hits(rectangle, new Rect(30, 20, 20, 30)));
        Assert.False(MarkupSession.Hits(rectangle, new Rect(41, 31, 10, 10)));
        Assert.False(MarkupSession.Hits(rectangle, new Rect(8, 20, 1.5, 4)));
    }

    private static PdfMarkup Draw(MarkupKind kind, Point start, Point end)
    {
        var session = new MarkupSession();
        session.Press(start, Page);
        session.Move(end, Page);
        return Assert.IsType<PdfMarkup>(session.Release(kind, 1, Red, 2, PdfMarkup.MaximumOpacity));
    }
}
