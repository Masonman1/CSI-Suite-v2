using System.Windows;
using Xunit;

namespace PdfViewer.Tests;

public sealed class CropSessionTests
{
    private static readonly Size Page = new(100, 100);
    private const double Handle = 8;

    [Fact]
    public void Drag_creates_one_rectangle_in_either_direction()
    {
        Assert.Equal(new Rect(20, 30, 40, 40), Draw(new Point(20, 30), new Point(60, 70)));
        Assert.Equal(new Rect(20, 30, 40, 40), Draw(new Point(60, 70), new Point(20, 30)));
    }

    [Fact]
    public void Tiny_drag_is_discarded()
    {
        var session = new CropSession();
        session.Press(new Point(5, 5), Page, Handle);
        session.Move(new Point(5.2, 5.4), Page);
        session.Release();
        Assert.Null(session.Rectangle);
    }

    [Fact]
    public void Press_outside_replaces_the_rectangle()
    {
        var session = Seed();
        session.Press(new Point(90, 90), Page, Handle);
        Assert.Equal(new Rect(90, 90, 0, 0), session.Rectangle);
    }

    [Fact]
    public void Handles_resize_on_the_dragged_axis()
    {
        AssertResize(new Point(10, 20), new Point(4, 8), new Rect(4, 8, 36, 52));
        AssertResize(new Point(25, 20), new Point(25, 8), new Rect(10, 8, 30, 52));
        AssertResize(new Point(40, 20), new Point(55, 12), new Rect(10, 12, 45, 48));
        AssertResize(new Point(40, 40), new Point(70, 40), new Rect(10, 20, 60, 40));
        AssertResize(new Point(40, 60), new Point(70, 75), new Rect(10, 20, 60, 55));
        AssertResize(new Point(25, 60), new Point(25, 80), new Rect(10, 20, 30, 60));
        AssertResize(new Point(10, 60), new Point(5, 70), new Rect(5, 20, 35, 50));
        AssertResize(new Point(10, 40), new Point(4, 40), new Rect(4, 20, 36, 40));
    }

    [Fact]
    public void Corner_handle_wins_when_it_overlaps_an_edge()
    {
        var session = new CropSession();
        session.Press(new Point(0, 0), Page, Handle);
        session.Move(new Point(4, 40), Page);
        session.Release();

        session.Press(new Point(1, 2), Page, Handle);
        session.Move(new Point(8, 12), Page);
        session.Release();

        Assert.Equal(new Rect(3, 12, 1, 28), session.Rectangle);
    }

    [Fact]
    public void Resize_clamps_to_the_page_and_does_not_flip()
    {
        AssertResize(new Point(40, 40), new Point(150, 40), new Rect(10, 20, 90, 40));
        AssertResize(new Point(40, 40), new Point(0, 40), new Rect(10, 20, 1, 40));
    }

    [Fact]
    public void Drag_inside_moves_without_changing_size()
    {
        var session = Seed();
        session.Press(new Point(20, 40), Page, Handle);
        session.Move(new Point(35, 48), Page);
        session.Release();
        Assert.Equal(new Rect(25, 28, 30, 40), session.Rectangle);
    }

    [Fact]
    public void Move_stays_inside_the_page()
    {
        var session = Seed();
        session.Press(new Point(20, 40), Page, Handle);
        session.Move(new Point(-30, -30), Page);
        session.Release();
        Assert.Equal(new Rect(0, 0, 30, 40), session.Rectangle);

        session.Press(new Point(10, 10), Page, Handle);
        session.Move(new Point(200, 200), Page);
        session.Release();
        Assert.Equal(new Rect(70, 60, 30, 40), session.Rectangle);
    }

    private static void AssertResize(Point press, Point move, Rect expected)
    {
        var session = Seed();
        session.Press(press, Page, Handle);
        session.Move(move, Page);
        session.Release();
        Assert.Equal(expected, session.Rectangle);
    }

    private static CropSession Seed()
    {
        var session = new CropSession();
        session.Press(new Rect(10, 20, 30, 40).TopLeft, Page, Handle);
        session.Move(new Rect(10, 20, 30, 40).BottomRight, Page);
        session.Release();
        Assert.Equal(new Rect(10, 20, 30, 40), session.Rectangle);
        return session;
    }

    private static Rect? Draw(Point start, Point end)
    {
        var session = new CropSession();
        session.Press(start, Page, Handle);
        session.Move(end, Page);
        session.Release();
        return session.Rectangle;
    }
}
