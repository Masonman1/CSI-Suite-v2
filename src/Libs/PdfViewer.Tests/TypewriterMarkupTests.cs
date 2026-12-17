using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class TypewriterMarkupTests
{
    [Fact]
    public void Click_selects_and_double_click_edits_over_the_text()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.MarkupColor = Colors.Red;
            control.MarkupFontSize = 14;
            control.BeginTypewriter();
            var at = new Point(30, 50);
            ViewerTestHost.Drag(window, control.PageImage, at, at);
            MarkupTests.CommitText(control, "Hello");

            ViewerTestHost.Drag(window, control.PageImage, at, at);
            var selected = Assert.Single(control.SelectedText);
            Assert.Equal("Hello", selected.Text);
            Assert.Equal(0, EditorCount(control));
            var corner = TextMarkupLayout.Frame(selected).TopLeft;
            Assert.True(
                MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, Round(corner.X), Round(corner.Y))),
                "selection handle");

            ViewerTestHost.Drag(window, control.PageImage, at, at);
            var editor = MarkupTests.Editor(control);
            Assert.Equal("Hello", editor.Text);
            var origin = TextMarkupLayout.Origin(selected, 1);
            Assert.True(Math.Abs(editor.Margin.Left - origin.X) < 1 && Math.Abs(editor.Margin.Top - origin.Y) < 1, $"editor {editor.Margin} origin {origin}");
            Assert.False(
                MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, Round(corner.X), Round(corner.Y))),
                "handle stayed during edit");

            editor.Text = "Nope";
            ViewerTestHost.RaiseKey(control, Key.Escape);
            var kept = Assert.Single(control.TextMarkupsOn(1));
            Assert.Equal("Hello", kept.Text);
            Assert.Equal(0, EditorCount(control));
            var restored = TextMarkupLayout.Frame(kept).TopLeft;
            Assert.True(
                MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, Round(restored.X), Round(restored.Y))),
                "selection handle after cancel");
        });
    }

    [Fact]
    public void Shift_enter_inserts_a_line_and_the_frame_grows()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            var at = new Point(30, 50);
            ViewerTestHost.Drag(window, control.PageImage, at, at);
            MarkupTests.CommitText(control, "Hi");
            var before = TextMarkupLayout.Frame(Assert.Single(control.TextMarkupsOn(1)));

            ViewerTestHost.Drag(window, control.PageImage, at, at);
            ViewerTestHost.Drag(window, control.PageImage, at, at);
            var editor = MarkupTests.Editor(control);
            editor.Text = "Hi";
            editor.SelectionStart = 2;
            editor.SelectionLength = 0;
            ViewerTestHost.RaiseKey(control, Key.LeftShift);
            ViewerTestHost.RaiseKey(control, Key.Enter);
            Assert.Equal("Hi" + Environment.NewLine, editor.Text);
            editor.Text = "Hi" + Environment.NewLine + "Yo";
            ViewerTestHost.RaiseKeyUp(control, Key.LeftShift);
            ViewerTestHost.RaiseKey(control, Key.Enter);

            var stored = Assert.Single(control.TextMarkupsOn(1));
            Assert.Equal("Hi" + Environment.NewLine + "Yo", stored.Text);
            Assert.True(TextMarkupLayout.Frame(stored).Height > before.Height, "frame did not grow");
            Assert.Equal(0, EditorCount(control));
        });
    }

    [Fact]
    public void Drag_moves_a_selected_typewriter_on_both_axes_while_shift_is_down()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            var at = new Point(40, 60);
            ViewerTestHost.Drag(window, control.PageImage, at, at);
            MarkupTests.CommitText(control, "Go");
            ViewerTestHost.Drag(window, control.PageImage, at, at);
            Assert.Single(control.SelectedText);

            ViewerTestHost.RaiseKey(control, Key.LeftShift);
            var next = new Point(58, 74);
            ViewerTestHost.Drag(window, control.PageImage, at, next);
            ViewerTestHost.RaiseKeyUp(control, Key.LeftShift);

            var moved = Assert.Single(control.TextMarkupsOn(1));
            Assert.Equal("Go", moved.Text);
            MarkupEditTests.AssertNear(moved.Start, next);
            MarkupEditTests.AssertNear(moved.End, next);

            ViewerTestHost.RaiseKey(control, Key.Escape);
            PdfViewerControlTests.Click(control.SelectButton);
            ViewerTestHost.Drag(window, control.PageImage, next, next);
            var again = new Point(next.X + 12, next.Y + 9);
            ViewerTestHost.Drag(window, control.PageImage, next, again);
            moved = Assert.Single(control.TextMarkupsOn(1));
            MarkupEditTests.AssertNear(moved.Start, again);
            MarkupEditTests.AssertNear(moved.End, again);
        });
    }

    private static int EditorCount(PdfViewerControl control)
    {
        var count = 0;
        foreach (var slot in control.PageHost.Children.OfType<PageSlot>())
        {
            foreach (var child in slot.Children)
            {
                if (child is TextBox)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int Round(double value)
    {
        return (int)Math.Round(value);
    }
}
