using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupTests
{
    [Fact]
    public void Drag_creates_a_line_with_the_current_color_and_thickness()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));

            var line = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(MarkupKind.Line, line.Kind);
            AssertNear(line.Start, new Point(20, 30));
            AssertNear(line.End, new Point(60, 70));
            Assert.Equal(Colors.Red, line.Color);
            Assert.Equal(2d, line.Thickness);
            Assert.True(control.MarkupLayer.IsShown);
        });
    }

    [Fact]
    public void Drag_creates_a_rectangle_and_keeps_the_earlier_stroke()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));

            control.BeginRectangle();
            control.MarkupColor = Colors.Blue;
            control.MarkupThickness = 4;
            ViewerTestHost.Drag(window, control.PageImage, new Point(10, 15), new Point(40, 55));

            var markups = control.MarkupsOn(1);
            Assert.Equal(2, markups.Count);
            Assert.Equal(Colors.Red, markups[0].Color);
            Assert.Equal(2d, markups[0].Thickness);
            Assert.Equal(MarkupKind.Rectangle, markups[1].Kind);
            AssertNear(markups[1].Start, new Point(10, 15));
            AssertNear(markups[1].End, new Point(40, 55));
            Assert.Equal(Colors.Blue, markups[1].Color);
            Assert.Equal(4d, markups[1].Thickness);
        });
    }

    [Fact]
    public void Thickness_rejects_zero_and_negative()
    {
        ViewerTestHost.RunSta(() =>
        {
            using var control = new PdfViewerControl();
            control.Load(ViewerTestHost.SamplePath);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.MarkupThickness = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.MarkupThickness = -1);
        });
    }

    [Fact]
    public void Page_change_keeps_markups_on_their_page()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            var created = Assert.Single(control.MarkupsOn(1));

            control.CurrentPage = 2;
            Assert.Empty(control.MarkupsOn(2));
            Assert.False(control.MarkupLayer.IsShown);

            control.CurrentPage = 1;
            var kept = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(created.Start, kept.Start);
            Assert.Equal(created.End, kept.End);
            Assert.Equal(created.Color, kept.Color);
            Assert.Equal(created.Thickness, kept.Thickness);
            Assert.True(control.MarkupLayer.IsShown);
        });
    }

    [Fact]
    public void Escape_keeps_the_markup_and_restores_pan()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            window.Width = 120;
            window.Height = 120;
            control.UpdateLayout();
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            ViewerTestHost.RaiseKey(control, Key.Escape);

            Assert.Single(control.MarkupsOn(1));
            control.Zoom = 4;
            control.Viewport.ScrollToHorizontalOffset(80);
            control.UpdateLayout();
            var start = control.Viewport.HorizontalOffset;
            ViewerTestHost.Drag(window, control.Viewport, new Point(40, 40), new Point(110, 40));
            Assert.True(control.Viewport.HorizontalOffset < start, $"start={start} offset={control.Viewport.HorizontalOffset}");
        });
    }

    [Fact]
    public void Escape_then_crop_still_confirms()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            ViewerTestHost.RaiseKey(control, Key.Escape);

            control.BeginCrop();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Rect? confirmed = null;
            control.CropConfirmed += (_, rect) => confirmed = rect;
            ViewerTestHost.RaiseKey(control, Key.Enter);
            Assert.True(confirmed is Rect rect && rect.Width > 1 && rect.Height > 1);
            Assert.Single(control.MarkupsOn(1));
        });
    }

    [Fact]
    public void Click_creates_a_typewriter_with_text_font_size_and_color()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            control.MarkupColor = Colors.Red;
            control.MarkupFontSize = 14;
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(55, 40));
            CommitText(control, "Hello");

            var text = Assert.Single(control.TextMarkupsOn(1));
            Assert.Equal(TextMarkupKind.Typewriter, text.Kind);
            AssertNear(text.Start, new Point(20, 30));
            Assert.Equal(text.Start, text.End);
            Assert.Equal("Hello", text.Text);
            Assert.Equal(14d, text.FontSize);
            Assert.Equal(Colors.Red, text.Color);
            Assert.True(control.MarkupLayer.IsShown);
            Assert.Empty(Editors(control));
        });
    }

    [Fact]
    public void Drag_creates_a_text_box_and_keeps_the_earlier_text()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            control.MarkupColor = Colors.Red;
            control.MarkupFontSize = 14;
            ViewerTestHost.Drag(window, control.PageImage, new Point(8, 8), new Point(8, 8));
            CommitText(control, "One");

            control.BeginTextBox();
            control.MarkupColor = Colors.Blue;
            control.MarkupFontSize = 18;
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 40), new Point(80, 70));
            CommitText(control, "Two");

            var markups = control.TextMarkupsOn(1);
            Assert.Equal(2, markups.Count);
            Assert.Equal(TextMarkupKind.Typewriter, markups[0].Kind);
            Assert.Equal("One", markups[0].Text);
            Assert.Equal(14d, markups[0].FontSize);
            Assert.Equal(Colors.Red, markups[0].Color);
            Assert.Equal(TextMarkupKind.TextBox, markups[1].Kind);
            AssertNear(markups[1].Start, new Point(40, 40));
            AssertNear(markups[1].End, new Point(80, 70));
            Assert.Equal("Two", markups[1].Text);
            Assert.Equal(18d, markups[1].FontSize);
            Assert.Equal(Colors.Blue, markups[1].Color);
        });
    }

    [Fact]
    public void Empty_text_is_not_stored()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));
            ViewerTestHost.RaiseKey(control, Key.Enter);
            Assert.Empty(control.TextMarkupsOn(1));
            Assert.Empty(Editors(control));
        });
    }

    [Fact]
    public void Click_edits_text_font_size_and_color_without_moving_the_markup()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            control.MarkupColor = Colors.Red;
            control.MarkupFontSize = 14;
            ViewerTestHost.Drag(window, control.PageImage, new Point(8, 8), new Point(8, 8));
            CommitText(control, "One");

            control.BeginTextBox();
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 40), new Point(80, 70));
            CommitText(control, "Two");
            var box = control.TextMarkupsOn(1)[1];

            control.MarkupColor = Colors.Green;
            control.MarkupFontSize = 20;
            ViewerTestHost.Drag(window, control.PageImage, new Point(55, 55), new Point(55, 55));
            var editor = Assert.Single(Editors(control));
            Assert.Equal("Two", editor.Text);
            CommitText(control, "Edited");

            var markups = control.TextMarkupsOn(1);
            Assert.Equal(2, markups.Count);
            Assert.Equal("One", markups[0].Text);
            Assert.Equal(Colors.Red, markups[0].Color);
            Assert.Equal("Edited", markups[1].Text);
            Assert.Equal(20d, markups[1].FontSize);
            Assert.Equal(Colors.Green, markups[1].Color);
            Assert.Equal(box.Start, markups[1].Start);
            Assert.Equal(box.End, markups[1].End);
            Assert.Equal(box.Page, markups[1].Page);
            Assert.Equal(TextMarkupKind.TextBox, markups[1].Kind);
        });
    }

    [Fact]
    public void Empty_edit_leaves_the_stored_text()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTextBox();
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 40), new Point(80, 70));
            CommitText(control, "Keep");
            ViewerTestHost.Drag(window, control.PageImage, new Point(55, 55), new Point(55, 55));
            CommitText(control, "");
            var text = Assert.Single(control.TextMarkupsOn(1));
            Assert.Equal("Keep", text.Text);
        });
    }

    [Fact]
    public void Escape_during_edit_keeps_the_stored_text_and_the_tool()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTextBox();
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 40), new Point(80, 70));
            CommitText(control, "One");
            ViewerTestHost.Drag(window, control.PageImage, new Point(55, 55), new Point(55, 55));
            Assert.Equal("One", Editor(control).Text);
            Editor(control).Text = "Nope";
            ViewerTestHost.RaiseKey(control, Key.Escape);

            var text = Assert.Single(control.TextMarkupsOn(1));
            Assert.Equal("One", text.Text);
            Assert.Empty(Editors(control));

            ViewerTestHost.Drag(window, control.PageImage, new Point(8, 8), new Point(28, 24));
            Assert.Single(Editors(control));
        });
    }

    [Fact]
    public void Click_away_commits()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            control.MarkupColor = Colors.Red;
            control.MarkupFontSize = 12;
            ViewerTestHost.Drag(window, control.PageImage, new Point(8, 8), new Point(8, 8));
            Editor(control).Text = "One";
            ViewerTestHost.Drag(window, control.PageImage, new Point(80, 80), new Point(80, 80));

            var text = Assert.Single(control.TextMarkupsOn(1));
            Assert.Equal("One", text.Text);
            Assert.Equal(12d, text.FontSize);
            Assert.Equal(Colors.Red, text.Color);
            Assert.Equal(string.Empty, Editor(control).Text);
        });
    }

    [Fact]
    public void Page_change_keeps_text_on_its_page()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));
            CommitText(control, "Stay");
            var created = Assert.Single(control.TextMarkupsOn(1));

            control.CurrentPage = 2;
            Assert.Empty(control.TextMarkupsOn(2));
            Assert.False(control.MarkupLayer.IsShown);

            control.CurrentPage = 1;
            var kept = Assert.Single(control.TextMarkupsOn(1));
            Assert.Equal(created.Text, kept.Text);
            Assert.Equal(created.Start, kept.Start);
            Assert.Equal(created.FontSize, kept.FontSize);
            Assert.Equal(created.Color, kept.Color);
            Assert.True(control.MarkupLayer.IsShown);

            control.Zoom = 2;
            kept = Assert.Single(control.TextMarkupsOn(1));
            Assert.Equal(created.Start, kept.Start);
            Assert.True(control.MarkupLayer.IsShown);
        });
    }

    [Fact]
    public void Page_change_drops_uncommitted_text()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));
            Editor(control).Text = "Draft";
            control.CurrentPage = 2;
            control.CurrentPage = 1;
            Assert.Empty(control.TextMarkupsOn(1));
            Assert.Empty(Editors(control));
        });
    }

    [Fact]
    public void Load_clears_text_markups()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));
            CommitText(control, "Gone");
            control.Load(ViewerTestHost.SamplePath);
            Assert.Empty(control.TextMarkupsOn(1));
            Assert.Empty(Editors(control));
            Assert.False(control.MarkupLayer.IsShown);
        });
    }

    [Fact]
    public void Save_then_load_keeps_text_while_split_and_extract_omit_it()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));
            CommitText(control, "OverlayOnly");
            var kept = Assert.Single(control.TextMarkupsOn(1));

            var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var savedPath = Path.Combine(directory, "saved.pdf");
            var path = Path.Combine(directory, "book.pdf");
            File.WriteAllBytes(savedPath, control.Save());
            File.Copy(ViewerTestHost.SamplePath, path);
            try
            {
                using (var loaded = new PdfViewerControl())
                {
                    loaded.Load(savedPath);
                    var text = Assert.Single(loaded.TextMarkupsOn(1));
                    Assert.Equal(kept.Text, text.Text);
                    Assert.Equal(kept.Start, text.Start);
                    Assert.Equal(kept.FontSize, text.FontSize);
                    Assert.Equal(kept.Color, text.Color);
                }

                Assert.DoesNotContain("OverlayOnly", Latin1(control.ExtractPages(1)));
                foreach (var file in control.SplitByPage(path))
                {
                    Assert.DoesNotContain("OverlayOnly", Latin1(File.ReadAllBytes(file)));
                }

                var still = Assert.Single(control.TextMarkupsOn(1));
                Assert.Equal(kept.Text, still.Text);
                Assert.Equal(kept.Start, still.Start);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        });
    }

    [Fact]
    public void Save_then_load_keeps_markups_from_the_file_and_the_session()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "marked.pdf");
        try
        {
            ViewerTestHost.RunShown(control =>
            {
                var window = Window.GetWindow(control)!;
                control.BeginLine();
                control.MarkupColor = Colors.Red;
                control.MarkupThickness = 2;
                ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
                control.AddBookmark(null, "Kept", 1);
                File.WriteAllBytes(path, control.Save());
            });

            ViewerTestHost.RunShown(control =>
            {
                var window = Window.GetWindow(control)!;
                control.Load(path);
                var loaded = Assert.Single(control.MarkupsOn(1));
                Assert.Equal(MarkupKind.Line, loaded.Kind);
                Assert.Equal(Colors.Red, loaded.Color);
                Assert.Equal(2d, loaded.Thickness);
                AssertNear(loaded.Start, new Point(20, 30));
                AssertNear(loaded.End, new Point(60, 70));
                Assert.Equal("Kept", Assert.Single(control.Bookmarks).Title);
                Assert.Equal(1, control.Bookmarks[0].Page);

                control.BeginLine();
                control.MarkupColor = Colors.Blue;
                control.MarkupThickness = 4;
                ViewerTestHost.Drag(window, control.PageImage, new Point(12, 16), new Point(36, 28));
                File.WriteAllBytes(Path.Combine(directory, "session.pdf"), control.Save());
            }, null, 800);

            ViewerTestHost.RunSta(() =>
            {
                using var control = new PdfViewerControl();
                control.Load(Path.Combine(directory, "session.pdf"));
                var lines = control.MarkupsOn(1);
                Assert.Equal(2, lines.Count);
                Assert.Equal(MarkupKind.Line, lines[0].Kind);
                Assert.Equal(Colors.Red, lines[0].Color);
                Assert.Equal(2d, lines[0].Thickness);
                AssertNear(lines[0].Start, new Point(20, 30));
                AssertNear(lines[0].End, new Point(60, 70));
                Assert.Equal(MarkupKind.Line, lines[1].Kind);
                Assert.Equal(Colors.Blue, lines[1].Color);
                Assert.Equal(4d, lines[1].Thickness);
                AssertNear(lines[1].Start, new Point(12, 16));
                AssertNear(lines[1].End, new Point(36, 28));
                Assert.Equal("Kept", Assert.Single(control.Bookmarks).Title);
                Assert.Equal(1, control.Bookmarks[0].Page);
            });
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void Text_markup_leaves_line_and_crop_working()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginTypewriter();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));
            CommitText(control, "Stay");

            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            var line = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(MarkupKind.Line, line.Kind);
            Assert.Equal("Stay", Assert.Single(control.TextMarkupsOn(1)).Text);

            control.BeginCrop();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Rect? confirmed = null;
            control.CropConfirmed += (_, rect) => confirmed = rect;
            ViewerTestHost.RaiseKey(control, Key.Enter);
            Assert.True(confirmed is Rect rect && rect.Width > 1 && rect.Height > 1);
            Assert.Equal("Stay", Assert.Single(control.TextMarkupsOn(1)).Text);
            Assert.Single(control.MarkupsOn(1));
        });
    }

    [Fact]
    public void Font_size_rejects_zero_and_negative()
    {
        ViewerTestHost.RunSta(() =>
        {
            using var control = new PdfViewerControl();
            control.Load(ViewerTestHost.SamplePath);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.MarkupFontSize = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.MarkupFontSize = -1);
        });
    }

    [Fact]
    public void Click_places_an_approved_stamp()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginApprovedStamp();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));

            var stamp = Assert.Single(control.StampsOn(1));
            Assert.Equal(StampKind.Approved, stamp.Kind);
            Assert.Null(stamp.Image);
            AssertNear(stamp.Position, new Point(20, 30));
            Assert.Equal(StampMarkup.DefaultScale, stamp.Scale);
            Assert.True(control.MarkupLayer.IsShown);
            Assert.Empty(control.MarkupsOn(1));
            Assert.Empty(control.TextMarkupsOn(1));
        });
    }

    [Fact]
    public void Drag_sets_the_stamp_scale_from_the_pointer_distance()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginDraftStamp();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 30));

            var stamp = Assert.Single(control.StampsOn(1));
            Assert.Equal(StampKind.Draft, stamp.Kind);
            AssertNear(stamp.Position, new Point(20, 30));
            Assert.True(Math.Abs(stamp.Scale - 40) < 2, $"scale={stamp.Scale}");
            Assert.True(control.MarkupLayer.IsShown);
        });
    }

    [Fact]
    public void Click_places_a_frozen_copy_of_an_image_stamp()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            var image = new WriteableBitmap(4, 2, 96, 96, PixelFormats.Bgra32, null);
            control.BeginImageStamp(image);
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));

            var stamp = Assert.Single(control.StampsOn(1));
            Assert.Null(stamp.Kind);
            var stored = Assert.IsAssignableFrom<BitmapSource>(stamp.Image);
            Assert.True(stored.IsFrozen);
            Assert.False(image.IsFrozen);
            Assert.NotSame(image, stored);
            Assert.Equal(4, stored.PixelWidth);
            Assert.Equal(2, stored.PixelHeight);
            AssertNear(stamp.Position, new Point(20, 30));
            Assert.Equal(StampMarkup.DefaultScale, stamp.Scale);
            Assert.True(control.MarkupLayer.IsShown);
        });
    }

    [Fact]
    public void Image_stamp_rejects_a_missing_image()
    {
        ViewerTestHost.RunSta(() =>
        {
            using var control = new PdfViewerControl();
            control.Load(ViewerTestHost.SamplePath);
            MarkupPropertyTests.Await(Assert.ThrowsAsync<ArgumentNullException>(() => control.BeginImageStamp(null!)));
        });
    }

    [Fact]
    public void Page_change_keeps_the_stamp_on_its_page()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginConfidentialStamp();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 30));
            var created = Assert.Single(control.StampsOn(1));

            control.CurrentPage = 2;
            Assert.Empty(control.StampsOn(2));
            Assert.False(control.MarkupLayer.IsShown);

            control.CurrentPage = 1;
            var kept = Assert.Single(control.StampsOn(1));
            Assert.Equal(created.Kind, kept.Kind);
            Assert.Equal(created.Position, kept.Position);
            Assert.Equal(created.Scale, kept.Scale);
            Assert.True(control.MarkupLayer.IsShown);

            control.Zoom = 2;
            kept = Assert.Single(control.StampsOn(1));
            Assert.Equal(created.Position, kept.Position);
            Assert.Equal(created.Scale, kept.Scale);
            Assert.True(control.MarkupLayer.IsShown);
        });
    }

    [Fact]
    public void Load_clears_stamps()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginApprovedStamp();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));
            Assert.Single(control.StampsOn(1));
            control.Load(ViewerTestHost.SamplePath);
            Assert.Empty(control.StampsOn(1));
            Assert.False(control.MarkupLayer.IsShown);
        });
    }

    [Fact]
    public void Save_split_and_extract_leave_stamps_off_the_file()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginApprovedStamp();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));

            Assert.DoesNotContain("APPROVED", Latin1(control.Save()));
            Assert.DoesNotContain("APPROVED", Latin1(control.ExtractPages(1)));
            var kept = Assert.Single(control.StampsOn(1));

            var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "book.pdf");
            File.Copy(ViewerTestHost.SamplePath, path);
            try
            {
                foreach (var file in control.SplitByPage(path))
                {
                    Assert.DoesNotContain("APPROVED", Latin1(File.ReadAllBytes(file)));
                }

                var stamp = Assert.Single(control.StampsOn(1));
                Assert.Equal(kept.Kind, stamp.Kind);
                Assert.Equal(kept.Position, stamp.Position);
                Assert.Equal(kept.Scale, stamp.Scale);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        });
    }

    [Fact]
    public void Stamp_leaves_line_and_crop_working()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginFinalStamp();
            ViewerTestHost.Drag(window, control.PageImage, new Point(12, 16), new Point(12, 16));

            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            var line = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(MarkupKind.Line, line.Kind);
            Assert.Equal(StampKind.Final, Assert.Single(control.StampsOn(1)).Kind);

            control.BeginCrop();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Rect? confirmed = null;
            control.CropConfirmed += (_, rect) => confirmed = rect;
            ViewerTestHost.RaiseKey(control, Key.Enter);
            Assert.True(confirmed is Rect rect && rect.Width > 1 && rect.Height > 1);
            Assert.Equal(StampKind.Final, Assert.Single(control.StampsOn(1)).Kind);
            Assert.Single(control.MarkupsOn(1));
        });
    }

    [Fact]
    public void Escape_keeps_the_stamp_and_restores_pan()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            window.Width = 120;
            window.Height = 120;
            control.UpdateLayout();
            control.BeginApprovedStamp();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));
            ViewerTestHost.RaiseKey(control, Key.Escape);

            Assert.Single(control.StampsOn(1));
            control.Zoom = 4;
            control.Viewport.ScrollToHorizontalOffset(80);
            control.UpdateLayout();
            var start = control.Viewport.HorizontalOffset;
            ViewerTestHost.Drag(window, control.Viewport, new Point(40, 40), new Point(110, 40));
            Assert.True(control.Viewport.HorizontalOffset < start, $"start={start} offset={control.Viewport.HorizontalOffset}");
        });
    }

    internal static void CommitText(PdfViewerControl control, string text)
    {
        Editor(control).Text = text;
        ViewerTestHost.RaiseKey(control, Key.Enter);
    }

    internal static TextBox Editor(PdfViewerControl control)
    {
        return Assert.Single(Editors(control));
    }

    private static string Latin1(byte[] bytes)
    {
        return Encoding.Latin1.GetString(bytes);
    }

    private static IEnumerable<TextBox> Editors(PdfViewerControl control)
    {
        return control.PageHost.Children.OfType<PageSlot>().SelectMany(slot => slot.Children.OfType<TextBox>());
    }

    private static void AssertNear(Point actual, Point expected)
    {
        Assert.True(
            Math.Abs(actual.X - expected.X) < 1 && Math.Abs(actual.Y - expected.Y) < 1,
            $"expected {expected} actual {actual}");
    }
}
