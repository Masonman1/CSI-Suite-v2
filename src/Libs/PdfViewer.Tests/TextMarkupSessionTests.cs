using System.Windows;
using System.Windows.Media;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class TextMarkupSessionTests
{
    private static readonly Size Page = new(100, 100);
    private static readonly Color Red = Colors.Red;

    [Fact]
    public void Click_keeps_the_press_point_when_the_pointer_moves()
    {
        var session = new TextMarkupSession();
        session.Press(new Point(20, 30), Page);
        session.Move(new Point(60, 70), Page);
        Assert.Null(session.Draft(TextMarkupKind.Typewriter, 1, Red, TextMarkup.DefaultFontSize, TextStyle.Default));
        var markup = Assert.IsType<TextMarkup>(session.Release(TextMarkupKind.Typewriter, 1, Red, TextMarkup.DefaultFontSize, TextStyle.Default));
        Assert.Equal(TextMarkupKind.Typewriter, markup.Kind);
        Assert.Equal(new Point(20, 30), markup.Start);
        Assert.Equal(new Point(20, 30), markup.End);
        Assert.Equal(string.Empty, markup.Text);
    }

    [Fact]
    public void Drag_normalizes_a_text_box_in_either_direction()
    {
        var forward = Draw(new Point(20, 30), new Point(60, 70));
        var backward = Draw(new Point(60, 70), new Point(20, 30));
        Assert.Equal(TextMarkupKind.TextBox, forward.Kind);
        Assert.Equal(new Point(20, 30), forward.Start);
        Assert.Equal(new Point(60, 70), forward.End);
        Assert.Equal(forward.Start, backward.Start);
        Assert.Equal(forward.End, backward.End);
    }

    [Fact]
    public void Tiny_text_box_is_discarded()
    {
        var session = new TextMarkupSession();
        session.Press(new Point(10, 10), Page);
        session.Move(new Point(10.4, 40), Page);
        Assert.Null(session.Release(TextMarkupKind.TextBox, 1, Red, TextMarkup.DefaultFontSize, TextStyle.Default));
    }

    [Fact]
    public void Points_clamp_to_the_page()
    {
        var session = new TextMarkupSession();
        session.Press(new Point(-10, 20), Page);
        var typewriter = Assert.IsType<TextMarkup>(session.Release(TextMarkupKind.Typewriter, 1, Red, TextMarkup.DefaultFontSize, TextStyle.Default));
        Assert.Equal(new Point(0, 20), typewriter.Start);

        session.Press(new Point(-10, -5), Page);
        session.Move(new Point(150, 80), Page);
        var box = Assert.IsType<TextMarkup>(session.Release(TextMarkupKind.TextBox, 1, Red, TextMarkup.DefaultFontSize, TextStyle.Default));
        Assert.Equal(new Point(0, 0), box.Start);
        Assert.Equal(new Point(100, 80), box.End);
    }

    [Fact]
    public void Typewriter_baseline_sits_on_the_insertion_point()
    {
        ViewerTestHost.RunSta(() =>
        {
            var style = TextStyle.Default;
            var markup = new TextMarkup(
                TextMarkupKind.Typewriter,
                1,
                new Point(20, 40),
                new Point(20, 40),
                "Ag",
                16,
                Colors.Black,
                style);
            var origin = TextMarkupLayout.Origin(markup, 1);
            var formatted = TextMarkupLayout.Create("Ag", 16, Brushes.Black, 1, null, null, style);
            Assert.Equal(20, origin.X, 3);
            Assert.Equal(40, origin.Y + formatted.Baseline, 3);
            var frame = TextMarkupLayout.Frame(markup);
            var pad = OverlayResources.Get<double>(OverlayResources.TextPadKey);
            Assert.Equal(formatted.Width + (pad * 2), frame.Width, 3);
            Assert.Equal(formatted.Height + (pad * 2), frame.Height, 3);
            Assert.True(TextMarkupLayout.Hits(markup, markup.Start));
        });
    }

    [Fact]
    public void Hits_accepts_the_origin_and_the_inside_of_a_box()
    {
        ViewerTestHost.RunSta(() =>
        {
            var typewriter = new TextMarkup(
                TextMarkupKind.Typewriter,
                1,
                new Point(20, 30),
                new Point(20, 30),
                "Hi",
                TextMarkup.DefaultFontSize,
                Colors.Black,
                TextStyle.Default);
            Assert.True(TextMarkupLayout.Hits(typewriter, new Point(20, 30)));
            Assert.False(TextMarkupLayout.Hits(typewriter, new Point(0, 0)));

            var box = new TextMarkup(
                TextMarkupKind.TextBox,
                1,
                new Point(10, 10),
                new Point(40, 40),
                "Box",
                TextMarkup.DefaultFontSize,
                Colors.Black,
                TextStyle.Default);
            Assert.True(TextMarkupLayout.Hits(box, new Point(10, 10)));
            Assert.True(TextMarkupLayout.Hits(box, new Point(25, 25)));
            Assert.False(TextMarkupLayout.Hits(box, new Point(0, 0)));
        });
    }

    private static TextMarkup Draw(Point start, Point end)
    {
        var session = new TextMarkupSession();
        session.Press(start, Page);
        session.Move(end, Page);
        return Assert.IsType<TextMarkup>(session.Release(TextMarkupKind.TextBox, 1, Red, TextMarkup.DefaultFontSize, TextStyle.Default));
    }
}
