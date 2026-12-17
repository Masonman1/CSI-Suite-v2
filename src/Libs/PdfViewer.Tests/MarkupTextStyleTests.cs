using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Common.Core;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupTextStyleTests
{
    private const double PlainSize = 16;
    private const double BoxSize = 14;
    private const double EditedSize = 16;
    private const double StoredSize = 18;
    [Fact]
    public void Typewriter_and_text_box_apply_each_text_property_on_the_overlay()
    {
        ViewerTestHost.RunShown(control =>
        {
            MarkupPropertyTests.ShowBar(control, bar =>
            {
                var window = Window.GetWindow(control)!;
                control.BeginTypewriter();
                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.FontSize = PlainSize;
                control.MarkupProperties.FontFamily = "Segoe UI";
                control.MarkupProperties.Bold = false;
                control.MarkupProperties.Italic = false;
                control.MarkupProperties.Underline = false;
                control.MarkupProperties.Alignment = TextAlignment.Left;
                var plainTop = 4 + TextMarkupLayout.Baseline(PlainSize, TextStyle.Default, 1);
                ViewerTestHost.Drag(window, control.PageImage, new Point(6, plainTop), new Point(6, plainTop));
                MarkupTests.CommitText(control, "H");

                control.MarkupProperties.FontFamily = "Courier New";
                control.MarkupProperties.Bold = true;
                control.MarkupProperties.Italic = true;
                control.MarkupProperties.Underline = true;
                var styledTop = 4 + TextMarkupLayout.Baseline(
                    PlainSize,
                    new TextStyle("Courier New", true, true, true, TextAlignment.Left),
                    1);
                ViewerTestHost.Drag(window, control.PageImage, new Point(48, styledTop), new Point(48, styledTop));
                MarkupTests.CommitText(control, "H");

                control.BeginTextBox();
                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.AlignmentBox.Visibility);
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.FontFamily = "Arial";
                control.MarkupProperties.Bold = false;
                control.MarkupProperties.Italic = false;
                control.MarkupProperties.Underline = false;
                control.MarkupProperties.Alignment = TextAlignment.Right;
                control.MarkupProperties.FontSize = BoxSize;
                ViewerTestHost.Drag(window, control.PageImage, new Point(4, 40), new Point(92, 90));
                MarkupTests.CommitText(control, "Go");

                var markups = control.TextMarkupsOn(1);
                Assert.Equal(3, markups.Count);
                Assert.Equal(TextMarkupKind.Typewriter, markups[0].Kind);
                Assert.Equal("Segoe UI", markups[0].Style.FontFamily);
                Assert.False(markups[0].Style.Bold);
                Assert.False(markups[0].Style.Italic);
                Assert.False(markups[0].Style.Underline);
                Assert.Equal(TextAlignment.Left, markups[0].Style.Alignment);
                Assert.Equal(TextMarkupKind.Typewriter, markups[1].Kind);
                Assert.Equal("Courier New", markups[1].Style.FontFamily);
                Assert.True(markups[1].Style.Bold);
                Assert.True(markups[1].Style.Italic);
                Assert.True(markups[1].Style.Underline);
                Assert.Equal(TextMarkupKind.TextBox, markups[2].Kind);
                Assert.Equal("Arial", markups[2].Style.FontFamily);
                Assert.Equal(TextAlignment.Right, markups[2].Style.Alignment);
                Assert.False(markups[2].Style.Bold);
                Assert.Equal("Go", markups[2].Text);
                Assert.Equal(BoxSize, markups[2].FontSize);

                var shot = Shot.Take(control);
                var plain = shot.Area(4, 8, 36, 24);
                var styled = shot.Area(40, 6, 70, 24);
                Assert.True(plain.Count > 0, $"plain glyph missing {plain}");
                Assert.True(styled.Width > plain.Width, $"styled {styled} plain {plain}");
                Assert.True(shot.Row(8, 40, 70).Left > shot.Row(16, 40, 70).Left, "italic did not slant");
                Assert.Equal(0, shot.Row(18, 40, 70).Count);
                Assert.True(shot.Row(21, 40, 70).Count > 0, "underline did not paint");
                var aligned = shot.Rightmost(42, 54, 10, 86);
                Assert.True(aligned.Left > 60, $"right alignment stayed left {aligned}");
            });
        });
    }

    [Fact]
    public void Selection_shows_text_properties_and_edits_only_the_selected_markup()
    {
        ViewerTestHost.RunShown(control =>
        {
            MarkupPropertyTests.ShowBar(control, bar =>
            {
                var window = Window.GetWindow(control)!;
                control.BeginTextBox();
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.FontSize = TextMarkup.DefaultFontSize;
                ViewerTestHost.Drag(window, control.PageImage, new Point(4, 4), new Point(92, 40));
                MarkupTests.CommitText(control, "Go");
                ViewerTestHost.Drag(window, control.PageImage, new Point(4, 48), new Point(92, 92));
                MarkupTests.CommitText(control, "Go");

                PdfViewerControlTests.Click(bar.StopButton);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
                PdfViewerControlTests.Click(control.SelectButton);
                ViewerTestHost.Drag(window, control.PageImage, new Point(20, 64), new Point(20, 64));

                Assert.Equal(control.TextMarkupsOn(1)[1].Style, Assert.Single(control.SelectedText).Style);
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StopButton.Visibility);
                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                Assert.Equal(MarkupDefaults.TextFamily, bar.FontFamilyBox.SelectedItem);
                Assert.False(bar.BoldButton.IsChecked);

                bar.FontFamilyBox.SelectedItem = "Courier New";
                bar.BoldButton.IsChecked = true;
                bar.ItalicButton.IsChecked = true;
                bar.UnderlineButton.IsChecked = true;
                bar.AlignmentBox.SelectedItem = TextAlignment.Right;
                bar.FontSlider.Value = EditedSize;

                var edited = control.TextMarkupsOn(1);
                Assert.Equal(MarkupDefaults.TextFamily, edited[0].Style.FontFamily);
                Assert.False(edited[0].Style.Bold);
                Assert.False(edited[0].Style.Italic);
                Assert.False(edited[0].Style.Underline);
                Assert.Equal(TextAlignment.Left, edited[0].Style.Alignment);
                Assert.Equal(TextMarkup.DefaultFontSize, edited[0].FontSize);
                Assert.Equal("Courier New", edited[1].Style.FontFamily);
                Assert.True(edited[1].Style.Bold);
                Assert.True(edited[1].Style.Italic);
                Assert.True(edited[1].Style.Underline);
                Assert.Equal(TextAlignment.Right, edited[1].Style.Alignment);
                Assert.Equal(EditedSize, edited[1].FontSize);
                Assert.Equal(TextMarkup.DefaultFontSize, control.MarkupFontSize);
                Assert.Equal(Colors.Red, edited[0].Color);
                Assert.Equal(Colors.Red, edited[1].Color);
                var shot = Shot.Take(control);
                var kept = shot.Rightmost(8, 28, 8, 88);
                var moved = shot.Rightmost(52, 78, 8, 88);
                Assert.True(kept.Left < 24, $"unselected text moved {kept}");
                Assert.True(moved.Left > 50, $"selected text did not move {moved}");

                ViewerTestHost.Drag(window, control.PageImage, new Point(2, 44), new Point(2, 44));
                Assert.Empty(control.SelectedText);
                control.BeginTypewriter();
                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                Assert.False(control.MarkupProperties.Bold);
                Assert.False(control.MarkupProperties.Italic);
                Assert.False(control.MarkupProperties.Underline);
                Assert.Equal(TextAlignment.Left, control.MarkupProperties.Alignment);
                Assert.Equal(MarkupDefaults.TextFamily, control.MarkupProperties.FontFamily);
                Assert.Equal(TextMarkup.DefaultFontSize, control.MarkupProperties.FontSize);
            });
        });
    }

    [Fact]
    public void Text_defaults_round_trip_through_UIPersistence()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            ViewerTestHost.RunShown(control =>
            {
                var store = new UIPersistence(path);
                MarkupPropertyTests.Await(control.RestoreMarkupDefaultsAsync(store));
                MarkupPropertyTests.Await(control.BeginTypewriter());
                control.MarkupProperties.FontFamily = "Arial";
                MarkupPropertyTests.Await(control.BeginTextBox());
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.FontFamily = "Courier New";
                control.MarkupProperties.Bold = true;
                control.MarkupProperties.Italic = true;
                control.MarkupProperties.Underline = true;
                control.MarkupProperties.Alignment = TextAlignment.Right;
                control.MarkupProperties.FontSize = StoredSize;
                MarkupPropertyTests.WaitForStored(
                    path,
                    store,
                    MarkupToolKind.TextBox,
                    Colors.Red,
                    MarkupMode.DefaultThickness,
                    PdfMarkup.MaximumOpacity,
                    fontFamily: "Courier New",
                    bold: true,
                    italic: true,
                    underline: true,
                    alignment: TextAlignment.Right);

                var next = new PdfViewerControl();
                try
                {
                    MarkupPropertyTests.Await(next.RestoreMarkupDefaultsAsync(store));
                    next.Load(ViewerTestHost.SamplePath);
                    var host = ViewerTestHost.Show(next);
                    try
                    {
                        MarkupPropertyTests.Await(next.BeginTypewriter());
                        Assert.Equal("Arial", next.MarkupProperties.FontFamily);
                        Assert.Equal(Colors.Black, next.MarkupProperties.Color);
                        Assert.Equal(TextMarkup.DefaultFontSize, next.MarkupProperties.FontSize);
                        MarkupPropertyTests.Await(next.BeginTextBox());
                        Assert.Equal("Courier New", next.MarkupProperties.FontFamily);
                        Assert.True(next.MarkupProperties.Bold);
                        Assert.True(next.MarkupProperties.Italic);
                        Assert.True(next.MarkupProperties.Underline);
                        Assert.Equal(TextAlignment.Right, next.MarkupProperties.Alignment);
                        Assert.Equal(StoredSize, next.MarkupProperties.FontSize);
                        Assert.Equal(Colors.Red, next.MarkupProperties.Color);
                        ViewerTestHost.Drag(host, next.PageImage, new Point(4, 8), new Point(92, 70));
                        MarkupTests.CommitText(next, "Go");
                        var box = Assert.Single(next.TextMarkupsOn(1));
                        Assert.Equal("Courier New", box.Style.FontFamily);
                        Assert.True(box.Style.Bold);
                        Assert.True(box.Style.Italic);
                        Assert.True(box.Style.Underline);
                        Assert.Equal(TextAlignment.Right, box.Style.Alignment);
                        Assert.Equal(StoredSize, box.FontSize);
                        Assert.Equal(Colors.Red, box.Color);
                        var aligned = Shot.Take(next).Rightmost(10, 36, 10, 86);
                        Assert.True(aligned.Left > 50, $"restored alignment did not paint {aligned}");
                    }
                    finally
                    {
                        host.Close();
                    }
                }
                finally
                {
                    next.Dispose();
                }
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Non_text_tools_hide_the_text_property_group()
    {
        ViewerTestHost.RunShown(control =>
        {
            MarkupPropertyTests.ShowBar(control, bar =>
            {
                control.BeginLine();
                Assert.Equal(Visibility.Collapsed, bar.FontProperties.Visibility);
                control.BeginRectangle();
                Assert.Equal(Visibility.Collapsed, bar.FontProperties.Visibility);
                control.BeginArrow();
                Assert.Equal(Visibility.Collapsed, bar.FontProperties.Visibility);
                control.BeginTypewriter();
                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StrokeProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.OpacityProperties.Visibility);
                control.BeginTextBox();
                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StrokeProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.OpacityProperties.Visibility);
                control.BeginCallout();
                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.StrokeProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.OpacityProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.CalloutColors.Visibility);
                control.BeginCloud();
                Assert.Equal(Visibility.Collapsed, bar.FontProperties.Visibility);
                control.BeginHighlight();
                Assert.Equal(Visibility.Collapsed, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StrokeProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.OpacityProperties.Visibility);
                control.BeginApprovedStamp();
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
            });
        });
    }

    private readonly record struct Ink(int Left, int Right, int Count)
    {
        public int Width => Right < 0 ? 0 : Right - Left + 1;
    }

    private sealed class Shot
    {
        private readonly byte[] _pixels;
        private readonly int _stride;
        private readonly int _width;
        private readonly int _height;

        private Shot(byte[] pixels, int stride, int width, int height)
        {
            _pixels = pixels;
            _stride = stride;
            _width = width;
            _height = height;
        }

        public static Shot Take(PdfViewerControl control)
        {
            var layer = control.MarkupLayer;
            layer.UpdateLayout();
            var width = Math.Max(1, (int)Math.Ceiling(layer.ActualWidth));
            var height = Math.Max(1, (int)Math.Ceiling(layer.ActualHeight));
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(layer);
            var stride = width * 4;
            var pixels = new byte[stride * height];
            bitmap.CopyPixels(pixels, stride, 0);
            return new Shot(pixels, stride, width, height);
        }

        public Ink Row(int y, int left, int right)
        {
            return Area(left, y, right, y);
        }

        public Ink Area(int left, int top, int right, int bottom)
        {
            var first = -1;
            var last = -1;
            var count = 0;
            var y0 = Math.Clamp(top, 0, _height - 1);
            var y1 = Math.Clamp(bottom, 0, _height - 1);
            var x0 = Math.Clamp(left, 0, _width - 1);
            var x1 = Math.Clamp(right, 0, _width - 1);
            for (var y = y0; y <= y1; y++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    if (!IsInk(y, x))
                    {
                        continue;
                    }

                    if (first < 0 || x < first)
                    {
                        first = x;
                    }

                    if (x > last)
                    {
                        last = x;
                    }

                    count++;
                }
            }

            return new Ink(first, last, count);
        }

        public Ink Rightmost(int top, int bottom, int left, int right)
        {
            var best = new Ink(-1, -1, 0);
            var y0 = Math.Clamp(top, 0, _height - 1);
            var y1 = Math.Clamp(bottom, 0, _height - 1);
            for (var y = y0; y <= y1; y++)
            {
                var row = Row(y, left, right);
                if (row.Count > 4 && (best.Count == 0 || row.Left > best.Left))
                {
                    best = row;
                }
            }

            return best;
        }

        private bool IsInk(int y, int x)
        {
            var index = (y * _stride) + (x * 4);
            var blue = _pixels[index];
            var red = _pixels[index + 2];
            var alpha = _pixels[index + 3];
            return alpha > 40 && red > 100 && red > blue + 40;
        }
    }
}
