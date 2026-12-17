using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Common.Core;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupPropertyTests
{
    [Fact]
    public void Opacity_rejects_values_outside_zero_to_one_hundred()
    {
        ViewerTestHost.RunSta(() =>
        {
            using var control = new PdfViewerControl();
            Assert.Throws<ArgumentOutOfRangeException>(() => control.MarkupOpacity = -1);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.MarkupOpacity = 101);
            control.MarkupOpacity = 0;
            Assert.Equal(0, control.MarkupOpacity);
            control.MarkupOpacity = PdfMarkup.MaximumOpacity;
            Assert.Equal(PdfMarkup.MaximumOpacity, control.MarkupOpacity);
        });
    }

    [Fact]
    public void Click_ctrl_shift_rectangle_clear_and_delete_select_lines_and_rectangles()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 30));
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 50), new Point(60, 50));
            control.BeginRectangle();
            ViewerTestHost.Drag(window, control.PageImage, new Point(70, 70), new Point(90, 90));

            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 30), new Point(40, 30));
            var first = Assert.Single(control.SelectedMarkups);
            Assert.Equal(MarkupKind.Line, first.Kind);

            ViewerTestHost.RaiseKey(control, Key.LeftCtrl);
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 50), new Point(40, 50));
            ViewerTestHost.RaiseKeyUp(control, Key.LeftCtrl);
            Assert.Equal(2, control.SelectedMarkups.Count);

            ViewerTestHost.Drag(window, control.PageImage, new Point(5, 5), new Point(5, 5));
            Assert.Empty(control.SelectedMarkups);

            ViewerTestHost.RaiseKey(control, Key.LeftShift);
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 30), new Point(40, 30));
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 50), new Point(40, 50));
            ViewerTestHost.RaiseKeyUp(control, Key.LeftShift);
            Assert.Equal(2, control.SelectedMarkups.Count);

            ViewerTestHost.RaiseKey(control, Key.Escape);
            Assert.Empty(control.SelectedMarkups);

            PdfViewerControlTests.Click(control.SelectButton);
            ViewerTestHost.Drag(window, control.PageImage, new Point(10, 20), new Point(65, 60));
            Assert.Equal(2, control.SelectedMarkups.Count);
            Assert.DoesNotContain(control.SelectedMarkups, markup => markup.Kind == MarkupKind.Rectangle);

            ViewerTestHost.RaiseKey(control, Key.Delete);
            Assert.Empty(control.SelectedMarkups);
            Assert.Equal(MarkupKind.Rectangle, Assert.Single(control.MarkupsOn(1)).Kind);
        });
    }

    [Fact]
    public void Property_edits_change_only_the_selection_and_leave_tool_defaults()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            control.MarkupOpacity = 80;
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 40), new Point(80, 40));
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 80), new Point(80, 80));
            ViewerTestHost.Drag(window, control.PageImage, new Point(50, 40), new Point(50, 40));

            control.MarkupProperties.Color = Colors.Blue;
            control.MarkupProperties.Thickness = 8;
            control.MarkupProperties.Opacity = 50;

            var markups = control.MarkupsOn(1);
            Assert.Equal(Colors.Blue, markups[0].Color);
            Assert.Equal(8, markups[0].Thickness);
            Assert.Equal(50, markups[0].Opacity);
            Assert.Equal(Colors.Red, markups[1].Color);
            Assert.Equal(2, markups[1].Thickness);
            Assert.Equal(80, markups[1].Opacity);
            Assert.Equal(Colors.Red, control.MarkupColor);
            Assert.Equal(2, control.MarkupThickness);
            Assert.Equal(80, control.MarkupOpacity);

            var selected = ViewerTestHost.Pixel(control.MarkupLayer, 50, 40);
            Assert.True(
                selected.A == 255 && selected.B > 200 && selected.R < 40 && selected.G is > 50 and < 100,
                $"selected={selected}");
            var other = ViewerTestHost.Pixel(control.MarkupLayer, 50, 80);
            Assert.True(other.R > 140 && other.B < 40, $"other={other}");
            var highlight = ViewerTestHost.Pixel(control.MarkupLayer, 50, 46);
            Assert.True(highlight.B > highlight.R && highlight.B > 80, $"highlight={highlight}");
        });
    }

    [Fact]
    public void Bar_slider_and_picker_edit_the_bound_surface()
    {
        ViewerTestHost.RunShown(control =>
        {
            var bar = new MarkupPropertyBar { Surface = control.MarkupProperties };
            var window = new Window
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = 240,
                Top = 240,
                Width = 720,
                Height = 160,
                ShowInTaskbar = false,
                Content = bar
            };
            window.Show();
            bar.UpdateLayout();

            bar.ThicknessSlider.Value = 5;
            Assert.Equal(5, control.MarkupThickness);
            bar.OpacitySlider.Value = 25;
            Assert.Equal(25, control.MarkupOpacity);

            using var dialog = MarkupColorDialog.Create(control.MarkupColor);
            dialog.Color = System.Drawing.Color.FromArgb(0, 0, 255);
            bar.ApplyDialog(dialog);
            Assert.Equal(Colors.Blue, control.MarkupColor);
            window.Close();
        });
    }

    [Fact]
    public void Bar_content_follows_tool_activation()
    {
        ViewerTestHost.RunShown(control =>
        {
            ShowBar(control, bar =>
            {
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
                control.BeginLine();
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal("Line", bar.ToolName.Text);
                control.BeginRectangle();
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal("Rectangle", bar.ToolName.Text);
                control.BeginTypewriter();
                Assert.Equal("Typewriter", bar.ToolName.Text);
            });
        });
    }

    [Fact]
    public void Bar_content_follows_tool_or_selection()
    {
        ViewerTestHost.RunShown(control =>
        {
            ShowBar(control, bar =>
            {
                var window = Window.GetWindow(control)!;
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);

                control.BeginLine();
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Visible, bar.StopButton.Visibility);
                Assert.Equal(control.MarkupColor, control.MarkupProperties.Color);
                Assert.Equal(control.MarkupThickness, control.MarkupProperties.Thickness);
                Assert.Equal(control.MarkupOpacity, control.MarkupProperties.Opacity);

                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.Thickness = 4;
                control.MarkupProperties.Opacity = 30;
                Assert.Equal(Colors.Red, control.MarkupColor);
                Assert.Equal(4, control.MarkupThickness);
                Assert.Equal(30, control.MarkupOpacity);

                ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 30));
                ViewerTestHost.Drag(window, control.PageImage, new Point(40, 30), new Point(40, 30));
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Visible, bar.StopButton.Visibility);
                Assert.Equal(Colors.Red, control.MarkupProperties.Color);
                Assert.Equal(4, control.MarkupProperties.Thickness);
                Assert.Equal(30, control.MarkupProperties.Opacity);

                control.MarkupProperties.Color = Colors.Blue;
                Assert.Equal(Colors.Blue, Assert.Single(control.MarkupsOn(1)).Color);
                Assert.Equal(Colors.Red, control.MarkupColor);
                Assert.Equal(Colors.Blue, control.MarkupProperties.Color);

                ViewerTestHost.Drag(window, control.PageImage, new Point(5, 5), new Point(5, 5));
                Assert.Empty(control.SelectedMarkups);
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Visible, bar.StopButton.Visibility);
                Assert.Equal(Colors.Red, control.MarkupProperties.Color);
                Assert.Equal(4, control.MarkupProperties.Thickness);
                Assert.Equal(30, control.MarkupProperties.Opacity);

                PdfViewerControlTests.Click(bar.StopButton);
                Assert.False(control.MarkupTool.IsActive);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);

                PdfViewerControlTests.Click(control.SelectButton);
                ViewerTestHost.Drag(window, control.PageImage, new Point(40, 30), new Point(40, 30));
                Assert.Equal(Colors.Blue, Assert.Single(control.SelectedMarkups).Color);
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StopButton.Visibility);
                Assert.Equal(Colors.Blue, control.MarkupProperties.Color);
                Assert.Equal(4, control.MarkupProperties.Thickness);
                Assert.Equal(30, control.MarkupProperties.Opacity);

                ViewerTestHost.RaiseKey(control, Key.Escape);
                Assert.Empty(control.SelectedMarkups);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
            });
        });
    }

    [Fact]
    public void Stop_and_escape_leave_tool_mode()
    {
        ViewerTestHost.RunShown(control =>
        {
            ShowBar(control, bar =>
            {
                control.BeginLine();
                Assert.True(control.MarkupTool.IsActive);
                PdfViewerControlTests.Click(bar.StopButton);
                Assert.False(control.MarkupTool.IsActive);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);

                control.BeginRectangle();
                Assert.True(control.MarkupTool.IsActive);
                ViewerTestHost.RaiseKey(control, Key.Escape);
                Assert.False(control.MarkupTool.IsActive);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
            });
        });
    }

    [Fact]
    public void Cursor_matches_the_active_markup_tool()
    {
        ViewerTestHost.RunShown(control =>
        {
            Assert.Equal(Cursors.Hand, control.Viewport.Cursor);
            control.BeginLine();
            Assert.Equal(Cursors.Arrow, control.Viewport.Cursor);
            control.BeginRectangle();
            Assert.Equal(Cursors.Arrow, control.Viewport.Cursor);
            control.BeginTypewriter();
            Assert.Same(TypewriterCursor.Beam, control.Viewport.Cursor);
            ViewerTestHost.RaiseKey(control, Key.Escape);
            Assert.Equal(Cursors.Hand, control.Viewport.Cursor);
        });
    }

    [Fact]
    public void Color_dialog_round_trips_the_chosen_color()
    {
        ViewerTestHost.RunShown(control =>
        {
            var bar = new MarkupPropertyBar { Surface = control.MarkupProperties };
            var original = Color.FromRgb(12, 34, 56);
            control.MarkupProperties.Color = original;
            using var dialog = MarkupColorDialog.Create(control.MarkupColor);
            Assert.Equal(original, MarkupColorDialog.Read(dialog));
            dialog.Color = System.Drawing.Color.FromArgb(240, 10, 20);
            bar.ApplyDialog(dialog);
            var chosen = Color.FromRgb(240, 10, 20);
            Assert.Equal(chosen, control.MarkupColor);
            using var returned = MarkupColorDialog.Create(control.MarkupColor);
            Assert.Equal(chosen, MarkupColorDialog.Read(returned));
        });
    }

    [Fact]
    public void Thickness_and_opacity_snap_to_integers()
    {
        ViewerTestHost.RunShown(control =>
        {
            ShowBar(control, bar =>
            {
                control.MarkupProperties.Thickness = 2.4;
                control.MarkupProperties.Opacity = 25.6;
                Assert.Equal(2, control.MarkupThickness);
                Assert.Equal(2, control.MarkupProperties.Thickness);
                Assert.Equal(26, control.MarkupOpacity);
                Assert.Equal(26, control.MarkupProperties.Opacity);
                Assert.Equal("2", bar.ThicknessBox.Text);
                Assert.Equal("26", bar.OpacityBox.Text);

                control.MarkupProperties.Thickness = 2.5;
                control.MarkupProperties.Opacity = 10.5;
                Assert.Equal(3, control.MarkupThickness);
                Assert.Equal(11, control.MarkupOpacity);

                bar.ThicknessBox.Text = "4.2";
                bar.ThicknessBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                Assert.Equal(4, control.MarkupThickness);
                Assert.Equal("4", bar.ThicknessBox.Text);

                bar.OpacityBox.Text = "8.6";
                bar.OpacityBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                Assert.Equal(9, control.MarkupOpacity);
                Assert.Equal("9", bar.OpacityBox.Text);

                bar.ThicknessSlider.Value = 6.2;
                bar.OpacitySlider.Value = 14.4;
                Assert.Equal(6, control.MarkupThickness);
                Assert.Equal(14, control.MarkupOpacity);
                Assert.Equal("6", bar.ThicknessBox.Text);
                Assert.Equal("14", bar.OpacityBox.Text);
            });
        });
    }

    [Fact]
    public void Changing_defaults_with_nothing_selected_round_trips_through_UIPersistence()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            ViewerTestHost.RunShown(control =>
            {
                var store = new UIPersistence(path);
                Await(control.RestoreMarkupDefaultsAsync(store));
                Await(control.BeginLine());
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.Thickness = 3;
                control.MarkupProperties.Opacity = 40;
                WaitForStored(path, store, MarkupToolKind.Line, Colors.Red, 3, 40);

                var next = new PdfViewerControl();
                try
                {
                    Await(next.RestoreMarkupDefaultsAsync(store));
                    next.Load(ViewerTestHost.SamplePath);
                    var host = ViewerTestHost.Show(next);
                    try
                    {
                        Await(next.BeginLine());
                        Assert.Equal(Colors.Red, next.MarkupColor);
                        Assert.Equal(3, next.MarkupThickness);
                        Assert.Equal(40, next.MarkupOpacity);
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
    public void Change_time_save_failure_raises_PersistenceFault()
    {
        var blocker = Path.Combine(Path.GetTempPath(), "csi-block-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(blocker, "x");
        try
        {
            ViewerTestHost.RunShown(control =>
            {
                var store = new UIPersistence(Path.Combine(blocker, "ui.json"));
                PersistenceFault? raised = null;
                control.PersistenceFault += (_, fault) => raised = fault;
                Await(control.RestoreMarkupDefaultsAsync(store));
                Await(control.BeginLine());
                control.MarkupProperties.Thickness = 4;
                ViewerTestHost.Until(() => raised is not null);
                var fault = Assert.IsType<PersistenceFault>(raised);
                Assert.True(PersistenceFault.Is(fault.Exception));
            });
        }
        finally
        {
            File.Delete(blocker);
        }
    }

    [Fact]
    public void Rapid_default_edits_persist_the_latest_values()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            ViewerTestHost.RunShown(control =>
            {
                var store = new UIPersistence(path);
                Await(control.RestoreMarkupDefaultsAsync(store));
                Await(control.BeginLine());
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.Color = Colors.Blue;
                control.MarkupProperties.Thickness = 2;
                control.MarkupProperties.Thickness = 7;
                control.MarkupProperties.Opacity = 10;
                control.MarkupProperties.Opacity = 55;
                WaitForStored(path, store, MarkupToolKind.Line, Colors.Blue, 7, 55);

                var next = new PdfViewerControl();
                try
                {
                    Await(next.RestoreMarkupDefaultsAsync(store));
                    next.Load(ViewerTestHost.SamplePath);
                    var host = ViewerTestHost.Show(next);
                    try
                    {
                        Await(next.BeginLine());
                        Assert.Equal(Colors.Blue, next.MarkupColor);
                        Assert.Equal(7, next.MarkupThickness);
                        Assert.Equal(55, next.MarkupOpacity);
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
                ViewerTestHost.Until(() =>
                {
                    try
                    {
                        File.Delete(path);
                        return true;
                    }
                    catch (IOException)
                    {
                        return false;
                    }
                });
            }
        }
    }

    [Fact]
    public void First_use_stores_only_that_tools_fallback()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            ViewerTestHost.RunShown(control =>
            {
                var store = new UIPersistence(path);
                Await(control.RestoreMarkupDefaultsAsync(store));
                Await(control.BeginLine());
                Assert.Equal(Colors.Red, control.MarkupColor);
                Assert.Equal(MarkupMode.DefaultThickness, control.MarkupThickness);
                Assert.Equal(PdfMarkup.MaximumOpacity, control.MarkupOpacity);
                WaitForStored(path, store, MarkupToolKind.Line, Colors.Red, MarkupMode.DefaultThickness, PdfMarkup.MaximumOpacity);
                var json = File.ReadAllText(path);
                Assert.Contains("Markup.Line.Color", json, StringComparison.Ordinal);
                Assert.DoesNotContain("Markup.Arrow.", json, StringComparison.Ordinal);

                Await(control.BeginTypewriter());
                Assert.Equal(Colors.Black, control.MarkupProperties.Color);
                Assert.Equal(TextMarkup.DefaultFontSize, control.MarkupProperties.FontSize);
                Assert.Equal(MarkupDefaults.TextFamily, control.MarkupProperties.FontFamily);
                WaitForStored(path, store, MarkupToolKind.Typewriter, Colors.Black, MarkupMode.DefaultThickness, PdfMarkup.MaximumOpacity);
                json = File.ReadAllText(path);
                Assert.Contains("Markup.Typewriter.FontFamily", json, StringComparison.Ordinal);
                Assert.Contains(MarkupDefaults.TextFamily, json, StringComparison.Ordinal);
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
    public void Switching_tools_restores_that_tools_defaults_and_stamps_hide_the_panel()
    {
        ViewerTestHost.RunShown(control =>
        {
            ShowBar(control, bar =>
            {
                var window = Window.GetWindow(control)!;
                control.BeginLine();
                control.MarkupProperties.Color = Colors.Blue;
                control.MarkupProperties.Thickness = 4;
                control.BeginArrow();
                Assert.Equal(Colors.Red, control.MarkupProperties.Color);
                Assert.Equal(MarkupMode.DefaultThickness, control.MarkupProperties.Thickness);
                Assert.Equal(Visibility.Visible, bar.ArrowProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.FontProperties.Visibility);
                control.MarkupProperties.Color = Colors.Green;
                control.BeginLine();
                Assert.Equal(Colors.Blue, control.MarkupProperties.Color);
                Assert.Equal(4, control.MarkupProperties.Thickness);
                Assert.Equal(Visibility.Collapsed, bar.ArrowProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.StrokeProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.OpacityProperties.Visibility);

                control.BeginApprovedStamp();
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
                ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));
                ViewerTestHost.RaiseKey(control, Key.Escape);
                PdfViewerControlTests.Click(control.SelectButton);
                ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(20, 30));
                Assert.NotEmpty(control.SelectedStamps);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
            });
        });
    }

    internal static void WaitForStored(
        string path,
        UIPersistence store,
        MarkupToolKind kind,
        Color color,
        double thickness,
        double opacity,
        ArrowEnds ends = ArrowEnds.End,
        ArrowHead head = ArrowHead.Filled,
        double headSize = ArrowEnd.DefaultSize,
        CloudShape shape = CloudShape.Rectangular,
        string? fontFamily = null,
        bool bold = false,
        bool italic = false,
        bool underline = false,
        TextAlignment alignment = TextAlignment.Left)
    {
        var profile = MarkupDefaults.Profile(kind);
        var expectedFamily = fontFamily ?? MarkupDefaults.TextFamily;
        DateTime? stableWrite = null;
        var stableSince = 0L;
        ViewerTestHost.Until(() =>
        {
            if (!File.Exists(path))
            {
                stableWrite = null;
                stableSince = 0;
                return false;
            }

            var written = File.GetLastWriteTimeUtc(path);
            if (stableWrite != written)
            {
                stableWrite = written;
                stableSince = Environment.TickCount64;
                return false;
            }

            if (Environment.TickCount64 - stableSince < 100)
            {
                return false;
            }

            StoredDefaults loaded = default;
            try
            {
                Await(Read());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return false;
            }

            if (loaded.Missing)
            {
                return false;
            }

            var values = loaded.Values;
            if (profile.Color && values.Color != color)
            {
                return false;
            }

            if (profile.Stroke && values.Thickness != thickness)
            {
                return false;
            }

            if (profile.Opacity && values.Opacity != opacity)
            {
                return false;
            }

            if (profile.Arrow && (values.Ends != ends || values.Head != head || values.HeadSize != headSize))
            {
                return false;
            }

            if (profile.Shape && values.Shape != shape)
            {
                return false;
            }

            return !profile.Text
                || (values.Style.FontFamily == expectedFamily
                    && values.Style.Bold == bold
                    && values.Style.Italic == italic
                    && values.Style.Underline == underline
                    && values.Style.Alignment == alignment);

            async Task Read()
            {
                loaded = await MarkupDefaults.ReadAsync(store, kind);
            }
        }, 10000);
    }

    internal static void Await(Task task)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var frame = new DispatcherFrame();
        task.ContinueWith(_ => dispatcher.BeginInvoke(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
        task.GetAwaiter().GetResult();
    }

    internal static void ShowBar(PdfViewerControl control, Action<MarkupPropertyBar> action)
    {
        var bar = new MarkupPropertyBar
        {
            Surface = control.MarkupProperties,
            Tool = control.MarkupTool,
        };
        var window = new Window
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 240,
            Top = 240,
            Width = 1400,
            Height = 160,
            ShowInTaskbar = false,
            Content = bar,
        };
        window.Show();
        try
        {
            bar.UpdateLayout();
            action(bar);
        }
        finally
        {
            window.Close();
        }
    }

}
