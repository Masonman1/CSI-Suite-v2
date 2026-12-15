using System.Windows;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class StampMarkupSessionTests
{
    private static readonly Size Page = new(100, 100);

    [Fact]
    public void Click_keeps_scale_one_when_travel_is_under_one()
    {
        var session = new StampMarkupSession();
        session.Press(new Point(20, 30), Page);
        session.Move(new Point(20.4, 30.4), Page);
        var markup = Assert.IsType<StampMarkup>(session.Release(StampKind.Approved, 1));
        Assert.Equal(StampKind.Approved, markup.Kind);
        Assert.Null(markup.Image);
        Assert.Equal(new Point(20, 30), markup.Position);
        Assert.Equal(StampMarkup.DefaultScale, markup.Scale);
    }

    [Fact]
    public void Drag_stores_the_press_point_and_the_pointer_distance()
    {
        var right = Draw(new Point(20, 30), new Point(23, 30));
        var left = Draw(new Point(20, 30), new Point(17, 30));
        Assert.Equal(StampKind.Draft, right.Kind);
        Assert.Equal(new Point(20, 30), right.Position);
        Assert.Equal(3d, right.Scale);
        Assert.Equal(right.Position, left.Position);
        Assert.Equal(right.Scale, left.Scale);
    }

    [Fact]
    public void Points_clamp_to_the_page()
    {
        var session = new StampMarkupSession();
        session.Press(new Point(-10, 20), Page);
        var click = Assert.IsType<StampMarkup>(session.Release(StampKind.Approved, 1));
        Assert.Equal(new Point(0, 20), click.Position);
        Assert.Equal(StampMarkup.DefaultScale, click.Scale);

        session.Press(new Point(-10, -5), Page);
        session.Move(new Point(150, 80), Page);
        var drag = Assert.IsType<StampMarkup>(session.Release(StampKind.Confidential, 1));
        Assert.Equal(new Point(0, 0), drag.Position);
        Assert.Equal(Math.Sqrt((100d * 100d) + (80d * 80d)), drag.Scale);
    }

    [Fact]
    public void Scale_rejects_zero_and_non_finite()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StampMarkup(StampKind.Approved, 1, new Point(0, 0), 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StampMarkup(StampKind.Approved, 1, new Point(0, 0), double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StampMarkup(StampKind.Final, 0, new Point(0, 0), 1));
    }

    [Fact]
    public void Labels_match_the_predefined_stamps()
    {
        Assert.Equal("APPROVED", StampMarkupLayout.Label(StampKind.Approved));
        Assert.Equal("DRAFT", StampMarkupLayout.Label(StampKind.Draft));
        Assert.Equal("CONFIDENTIAL", StampMarkupLayout.Label(StampKind.Confidential));
        Assert.Equal("FINAL", StampMarkupLayout.Label(StampKind.Final));
    }

    private static StampMarkup Draw(Point start, Point end)
    {
        var session = new StampMarkupSession();
        session.Press(start, Page);
        session.Move(end, Page);
        return Assert.IsType<StampMarkup>(session.Release(StampKind.Draft, 1));
    }
}
