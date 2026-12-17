using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupEditTests
{
    private static readonly Size Page = new(96, 96);

    [Fact]
    public void Click_selects_a_markup_and_an_empty_click_clears_it()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(70, 30));
            ViewerTestHost.RaiseKey(control, Key.Escape);

            ViewerTestHost.Drag(window, control.PageImage, new Point(45, 30), new Point(45, 30));
            Assert.Single(control.SelectedMarkups);

            ViewerTestHost.Drag(window, control.PageImage, new Point(10, 80), new Point(10, 80));
            Assert.Empty(control.SelectedMarkups);
            Assert.Single(control.MarkupsOn(1));
        });
    }

    [Fact]
    public void Resize_keeps_the_opposite_point()
    {
        var line = Line(new Point(20, 30), new Point(70, 50));
        var movedStart = line.With(MarkupHandle.Start, new Vector(6, 4), Page);
        Assert.Equal(new Point(26, 34), movedStart.Start);
        Assert.Equal(new Point(70, 50), movedStart.End);
        Assert.Equal(line.Color, movedStart.Color);
        Assert.Equal(line.Thickness, movedStart.Thickness);
        Assert.Equal(line.Opacity, movedStart.Opacity);

        var movedEnd = line.With(MarkupHandle.End, new Vector(-5, 2), Page);
        Assert.Equal(new Point(20, 30), movedEnd.Start);
        Assert.Equal(new Point(65, 52), movedEnd.End);

        var rectangle = Rectangle(new Point(10, 10), new Point(40, 30));
        var corner = rectangle.With(MarkupHandle.SouthEast, new Vector(15, 18), Page);
        Assert.Equal(new Point(10, 10), corner.Start);
        Assert.Equal(new Point(55, 48), corner.End);

        var west = corner.With(MarkupHandle.West, new Vector(8, 3), Page);
        Assert.Equal(new Point(18, 10), west.Start);
        Assert.Equal(new Point(55, 48), west.End);

        var north = west.With(MarkupHandle.North, new Vector(1, 6), Page);
        Assert.Equal(new Point(18, 16), north.Start);
        Assert.Equal(new Point(55, 48), north.End);
    }

    [Fact]
    public void Handle_hit_uses_line_vertices_and_rectangle_edges()
    {
        var line = Line(new Point(20, 30), new Point(70, 30));
        Assert.True(MarkupSession.TryHitHandle(line, new Point(20, 30), 8, out var start));
        Assert.Equal(MarkupHandle.Start, start);
        Assert.True(MarkupSession.TryHitHandle(line, new Point(70, 30), 8, out var end));
        Assert.Equal(MarkupHandle.End, end);
        Assert.False(MarkupSession.TryHitHandle(line, new Point(45, 30), 8, out _));
        Assert.False(line.HasHandle(MarkupHandle.North));

        var rectangle = Rectangle(new Point(10, 10), new Point(40, 30));
        Assert.True(MarkupSession.TryHitHandle(rectangle, new Point(10, 10), 8, out var corner));
        Assert.Equal(MarkupHandle.NorthWest, corner);
        Assert.True(MarkupSession.TryHitHandle(rectangle, new Point(40, 20), 8, out var edge));
        Assert.Equal(MarkupHandle.East, edge);
        Assert.False(MarkupSession.TryHitHandle(rectangle, new Point(25, 20), 8, out _));
        Assert.False(rectangle.HasHandle(MarkupHandle.Start));
    }

    [Fact]
    public void Move_updates_only_the_selected_markups()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 20), new Point(50, 20));
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 40), new Point(50, 40));
            control.BeginRectangle();
            ViewerTestHost.Drag(window, control.PageImage, new Point(60, 60), new Point(80, 80));

            ViewerTestHost.Drag(window, control.PageImage, new Point(35, 20), new Point(35, 20));
            Assert.Single(control.SelectedMarkups);
            ViewerTestHost.Drag(window, control.PageImage, new Point(35, 20), new Point(45, 28));

            var markups = control.MarkupsOn(1);
            Assert.Equal(3, markups.Count);
            AssertNear(markups[0].Start, new Point(30, 28));
            AssertNear(markups[0].End, new Point(60, 28));
            AssertNear(markups[1].Start, new Point(20, 40));
            AssertNear(markups[1].End, new Point(50, 40));
            AssertNear(markups[2].Start, new Point(60, 60));
            AssertNear(markups[2].End, new Point(80, 80));

            ViewerTestHost.RaiseKey(control, Key.LeftCtrl);
            ViewerTestHost.Drag(window, control.PageImage, new Point(35, 40), new Point(35, 40));
            ViewerTestHost.RaiseKeyUp(control, Key.LeftCtrl);
            Assert.Equal(2, control.SelectedMarkups.Count);

            ViewerTestHost.Drag(window, control.PageImage, new Point(35, 40), new Point(35, 48));
            markups = control.MarkupsOn(1);
            Assert.Equal(3, markups.Count);
            AssertNear(markups[0].Start, new Point(30, 36));
            AssertNear(markups[0].End, new Point(60, 36));
            AssertNear(markups[1].Start, new Point(20, 48));
            AssertNear(markups[1].End, new Point(50, 48));
            AssertNear(markups[2].Start, new Point(60, 60));
            AssertNear(markups[2].End, new Point(80, 80));
        });
    }

    [Fact]
    public void Select_tool_drag_moves_only_the_selection()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 24), new Point(50, 24));
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 44), new Point(50, 44));
            PdfViewerControlTests.Click(control.SelectButton);
            ViewerTestHost.RaiseKey(control, Key.Escape);
            Assert.False(control.MarkupTool.IsActive);

            ViewerTestHost.Drag(window, control.PageImage, new Point(35, 24), new Point(35, 24));
            Assert.Single(control.SelectedMarkups);
            ViewerTestHost.Drag(window, control.PageImage, new Point(35, 24), new Point(41, 30));

            var markups = control.MarkupsOn(1);
            Assert.Equal(2, markups.Count);
            AssertNear(markups[0].Start, new Point(26, 30));
            AssertNear(markups[0].End, new Point(56, 30));
            AssertNear(markups[1].Start, new Point(20, 44));
            AssertNear(markups[1].End, new Point(50, 44));
        });
    }

    [Fact]
    public void Resize_by_handle_updates_only_the_selected_markups()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(70, 50));
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 70), new Point(70, 70));
            control.BeginRectangle();
            ViewerTestHost.Drag(window, control.PageImage, new Point(10, 10), new Point(40, 30));

            ViewerTestHost.Drag(window, control.PageImage, new Point(45, 40), new Point(45, 40));
            Assert.Equal(MarkupKind.Line, Assert.Single(control.SelectedMarkups).Kind);
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(26, 34));

            var markups = control.MarkupsOn(1);
            Assert.Equal(3, markups.Count);
            AssertNear(markups[0].Start, new Point(26, 34));
            AssertNear(markups[0].End, new Point(70, 50));
            AssertNear(markups[1].Start, new Point(20, 70));
            AssertNear(markups[1].End, new Point(70, 70));
            AssertNear(markups[2].Start, new Point(10, 10));
            AssertNear(markups[2].End, new Point(40, 30));

            ViewerTestHost.Drag(window, control.PageImage, new Point(25, 20), new Point(25, 20));
            Assert.Equal(MarkupKind.Rectangle, Assert.Single(control.SelectedMarkups).Kind);
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 30), new Point(55, 48));
            ViewerTestHost.Drag(window, control.PageImage, new Point(10, 29), new Point(18, 29));

            markups = control.MarkupsOn(1);
            Assert.Equal(3, markups.Count);
            AssertNear(markups[0].Start, new Point(26, 34));
            AssertNear(markups[0].End, new Point(70, 50));
            AssertNear(markups[1].Start, new Point(20, 70));
            AssertNear(markups[1].End, new Point(70, 70));
            AssertNear(markups[2].Start, new Point(18, 10));
            AssertNear(markups[2].End, new Point(55, 48));
        });
    }

    [Fact]
    public void Resize_by_handle_updates_each_selected_markup()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginRectangle();
            ViewerTestHost.Drag(window, control.PageImage, new Point(10, 10), new Point(30, 30));
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 12), new Point(60, 36));
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(10, 50), new Point(40, 50));

            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 20), new Point(20, 20));
            ViewerTestHost.RaiseKey(control, Key.LeftCtrl);
            ViewerTestHost.Drag(window, control.PageImage, new Point(50, 24), new Point(50, 24));
            ViewerTestHost.RaiseKeyUp(control, Key.LeftCtrl);
            Assert.Equal(2, control.SelectedMarkups.Count);

            ViewerTestHost.Drag(window, control.PageImage, new Point(30, 20), new Point(36, 20));
            var markups = control.MarkupsOn(1);
            Assert.Equal(3, markups.Count);
            AssertNear(markups[0].Start, new Point(10, 10));
            AssertNear(markups[0].End, new Point(36, 30));
            AssertNear(markups[1].Start, new Point(40, 12));
            AssertNear(markups[1].End, new Point(66, 36));
            AssertNear(markups[2].Start, new Point(10, 50));
            AssertNear(markups[2].End, new Point(40, 50));
        });
    }

    [Fact]
    public void Handles_appear_on_the_selection_and_clear_with_it()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            control.MarkupColor = Colors.Red;
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(70, 30));
            control.BeginRectangle();
            ViewerTestHost.Drag(window, control.PageImage, new Point(24, 56), new Point(72, 88));

            Assert.False(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 20, 28)));
            Assert.False(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 24, 54)));
            Assert.False(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 22, 72)));

            ViewerTestHost.Drag(window, control.PageImage, new Point(45, 30), new Point(45, 30));
            Assert.Single(control.SelectedMarkups);
            Assert.True(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 20, 28)), "line vertex");
            Assert.False(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 24, 54)));

            ViewerTestHost.Drag(window, control.PageImage, new Point(48, 72), new Point(48, 72));
            Assert.Equal(MarkupKind.Rectangle, Assert.Single(control.SelectedMarkups).Kind);
            Assert.False(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 20, 28)));
            Assert.True(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 24, 54)), "rectangle vertex");
            Assert.True(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 22, 72)), "rectangle edge");

            ViewerTestHost.RaiseKey(control, Key.Escape);
            Assert.Empty(control.SelectedMarkups);
            Assert.False(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 20, 28)));
            Assert.False(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 24, 54)));
            Assert.False(IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 22, 72)));
        });
    }

    [Fact]
    public void Selecting_a_markup_moves_keyboard_focus_to_the_viewer()
    {
        TextBox host = null!;
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 30));
            Assert.True(host.Focus());
            Assert.False(control.IsKeyboardFocusWithin);

            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 30), new Point(40, 30));
            Assert.True(control.IsKeyboardFocused);
            Assert.Single(control.SelectedMarkups);
        }, () => host = new TextBox { Width = 80, Height = 24 }, 220, 280);
    }

    [Fact]
    public void Delete_removes_the_selection_after_focus_has_left_and_returned()
    {
        TextBox host = null!;
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 30));
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 50), new Point(60, 50));
            Assert.True(host.Focus());
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 30), new Point(40, 30));
            Assert.True(control.IsKeyboardFocused);
            Assert.Single(control.SelectedMarkups);

            Assert.True(host.Focus());
            Assert.False(control.IsKeyboardFocusWithin);
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 50), new Point(40, 50));
            Assert.True(control.IsKeyboardFocused);
            Assert.Equal(2, control.MarkupsOn(1).Count);

            var focused = Keyboard.FocusedElement as UIElement
                ?? throw new InvalidOperationException("Nothing has keyboard focus.");
            ViewerTestHost.RaiseKey(control, Key.Delete, focused);
            Assert.Empty(control.SelectedMarkups);
            Assert.Single(control.MarkupsOn(1));
        }, () => host = new TextBox { Width = 80, Height = 24 }, 220, 280);
    }

    private static PdfMarkup Line(Point start, Point end)
    {
        return new PdfMarkup(MarkupKind.Line, 1, start, end, Colors.Red, 2, PdfMarkup.MaximumOpacity);
    }

    private static PdfMarkup Rectangle(Point start, Point end)
    {
        return new PdfMarkup(MarkupKind.Rectangle, 1, start, end, Colors.Blue, 2, PdfMarkup.MaximumOpacity);
    }

    internal static void AssertNear(Point actual, Point expected)
    {
        Assert.True(
            Math.Abs(actual.X - expected.X) < 1 && Math.Abs(actual.Y - expected.Y) < 1,
            $"expected {expected} actual {actual}");
    }

    internal static bool IsHandle(Color color)
    {
        return color.A > 220 && color.R > 220 && color.G > 220 && color.B > 220;
    }
}
