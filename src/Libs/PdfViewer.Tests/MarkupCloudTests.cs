using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupCloudTests
{
    [Fact]
    public void Create_rectangular_and_freeform_clouds_and_both_render()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCloud();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 6;
            control.MarkupOpacity = PdfMarkup.MaximumOpacity;
            Assert.Equal(CloudShape.Rectangular, control.MarkupProperties.Shape);
            ViewerTestHost.Drag(window, control.PageImage, new Point(18, 18), new Point(70, 50));

            control.MarkupProperties.Shape = CloudShape.Freeform;
            ViewerTestHost.Drag(window, control.PageImage, new Point(16, 64), new Point(78, 96));

            var clouds = control.CloudsOn(1);
            Assert.Equal(2, clouds.Count);
            var rectangular = clouds[0];
            var freeform = clouds[1];
            Assert.Equal(CloudShape.Rectangular, rectangular.Shape);
            Assert.Empty(rectangular.Points);
            MarkupEditTests.AssertNear(rectangular.Start, new Point(18, 18));
            MarkupEditTests.AssertNear(rectangular.End, new Point(70, 50));
            AssertOutline(freeform, new Point(16, 64), new Point(78, 96));
            AssertRed(control, rectangular);
            AssertRed(control, freeform);

            ViewerTestHost.RaiseKey(control, Key.Escape);
            control.Zoom = 0.25;
            control.UpdateLayout();
            var crest = Crest(rectangular);
            var onPage = control.PageImage.TranslatePoint(crest, control.PageHost);
            var onMarkup = control.MarkupLayer.TranslatePoint(crest, control.PageHost);
            MarkupEditTests.AssertNear(onMarkup, onPage);
            Assert.True(onPage.X > 1 && onPage.Y > 1, $"page origin drifted, edge at {onPage}");
            AssertRed(control, rectangular);
            AssertRed(control, freeform);
        }, null, 640, 640);
    }

    [Fact]
    public void Changing_the_shape_property_updates_the_selected_cloud()
    {
        ViewerTestHost.RunShown(control =>
        {
            MarkupPropertyTests.ShowBar(control, bar =>
            {
                var window = Window.GetWindow(control)!;
                control.BeginCloud();
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Visible, bar.StopButton.Visibility);
                Assert.Equal(Visibility.Visible, bar.CloudProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.ArrowProperties.Visibility);
                Assert.Equal("Cloud", bar.ToolName.Text);
                Assert.Equal(Cursors.Arrow, control.Viewport.Cursor);
                Assert.Equal(CloudShape.Rectangular, bar.ShapeBox.SelectedItem);

                control.MarkupProperties.Thickness = 2.6;
                Assert.Equal(3, control.MarkupProperties.Thickness);
                control.MarkupProperties.Color = Colors.Red;
                ViewerTestHost.Drag(window, control.PageImage, new Point(18, 18), new Point(58, 42));
                ViewerTestHost.Drag(window, control.PageImage, new Point(18, 56), new Point(58, 84));
                ViewerTestHost.Drag(window, control.PageImage, new Point(38, 70), new Point(38, 70));

                bar.ShapeBox.SelectedItem = CloudShape.Freeform;
                control.MarkupProperties.Color = Colors.Blue;
                control.MarkupProperties.Thickness = 7;

                var edited = control.CloudsOn(1);
                Assert.Equal(CloudShape.Rectangular, edited[0].Shape);
                Assert.Equal(Colors.Red, edited[0].Color);
                Assert.Equal(3, edited[0].Thickness);
                Assert.Equal(CloudShape.Freeform, edited[1].Shape);
                Assert.Equal(4, edited[1].Points.Count);
                Assert.Equal(Colors.Blue, edited[1].Color);
                Assert.Equal(7, edited[1].Thickness);
                Assert.Equal(Colors.Red, control.MarkupColor);
                Assert.Equal(3, control.MarkupThickness);
                Assert.Equal(CloudShape.Freeform, control.MarkupProperties.Shape);
                Assert.Single(control.SelectedClouds);
                Assert.Empty(control.SelectedMarkups);
                Assert.Empty(control.SelectedCallouts);
                AssertRed(control, edited[0]);

                PdfViewerControlTests.Click(bar.StopButton);
                Assert.False(control.MarkupTool.IsActive);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
                Assert.Equal(CloudShape.Rectangular, control.MarkupProperties.Shape);

                PdfViewerControlTests.Click(control.SelectButton);
                ViewerTestHost.Drag(window, control.PageImage, new Point(38, 70), new Point(38, 70));
                Assert.Equal(CloudShape.Freeform, Assert.Single(control.SelectedClouds).Shape);
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StopButton.Visibility);
                Assert.Equal(Visibility.Visible, bar.CloudProperties.Visibility);
                Assert.Equal(CloudShape.Freeform, control.MarkupProperties.Shape);
                Assert.True(MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 18, 56)));
                Assert.True(MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 58, 84)));

                ViewerTestHost.RaiseKey(control, Key.Delete);
                Assert.Empty(control.SelectedClouds);
                var remaining = Assert.Single(control.CloudsOn(1));
                Assert.Equal(CloudShape.Rectangular, remaining.Shape);
                Assert.Equal(Colors.Red, remaining.Color);

                ViewerTestHost.RaiseKey(control, Key.Escape);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
            });
        });
    }

    [Fact]
    public void Move_and_resize_keep_the_cloud_shape()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCloud();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 6;
            ViewerTestHost.Drag(window, control.PageImage, new Point(18, 18), new Point(70, 50));
            control.MarkupProperties.Shape = CloudShape.Freeform;
            ViewerTestHost.Drag(window, control.PageImage, new Point(16, 64), new Point(78, 96));
            PdfViewerControlTests.Click(control.SelectButton);
            ViewerTestHost.RaiseKey(control, Key.Escape);
            Assert.False(control.MarkupTool.IsActive);

            ViewerTestHost.Drag(window, control.PageImage, new Point(44, 34), new Point(44, 34));
            Assert.Equal(CloudShape.Rectangular, Assert.Single(control.SelectedClouds).Shape);
            ViewerTestHost.Drag(window, control.PageImage, new Point(44, 34), new Point(54, 46));
            var moved = control.CloudsOn(1)[0];
            MarkupEditTests.AssertNear(moved.Start, new Point(28, 30));
            MarkupEditTests.AssertNear(moved.End, new Point(80, 62));
            Assert.Equal(CloudShape.Rectangular, moved.Shape);
            Assert.Empty(moved.Points);

            ViewerTestHost.Drag(window, control.PageImage, new Point(80, 62), new Point(96, 74));
            var resized = control.CloudsOn(1)[0];
            MarkupEditTests.AssertNear(resized.Start, new Point(28, 30));
            MarkupEditTests.AssertNear(resized.End, new Point(96, 74));
            Assert.Equal(CloudShape.Rectangular, resized.Shape);
            AssertRed(control, resized);

            ViewerTestHost.Drag(window, control.PageImage, new Point(47, 80), new Point(47, 80));
            Assert.Equal(CloudShape.Freeform, Assert.Single(control.SelectedClouds).Shape);
            ViewerTestHost.Drag(window, control.PageImage, new Point(47, 80), new Point(55, 68));
            var shifted = control.CloudsOn(1)[1];
            AssertOutline(shifted, new Point(24, 52), new Point(86, 84));

            ViewerTestHost.Drag(window, control.PageImage, shifted.End, new Point(shifted.End.X + 10, shifted.End.Y + 10));
            var scaled = control.CloudsOn(1)[1];
            AssertOutline(scaled, new Point(24, 52), new Point(shifted.End.X + 10, shifted.End.Y + 10));
            AssertRed(control, scaled);
        });
    }

    [Fact]
    public void Cloud_defaults_round_trip_through_UIPersistence()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            ViewerTestHost.RunShown(control =>
            {
                var store = new UIPersistence(path);
                MarkupPropertyTests.Await(control.RestoreMarkupDefaultsAsync(store));
                MarkupPropertyTests.Await(control.BeginCloud());
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.Thickness = 5;
                control.MarkupProperties.Opacity = 40;
                control.MarkupProperties.Shape = CloudShape.Freeform;
                MarkupPropertyTests.WaitForStored(
                    path,
                    store,
                    MarkupToolKind.Cloud,
                    Colors.Red,
                    5,
                    40,
                    shape: CloudShape.Freeform);

                var next = new PdfViewerControl();
                try
                {
                    MarkupPropertyTests.Await(next.RestoreMarkupDefaultsAsync(store));
                    next.Load(ViewerTestHost.SamplePath);
                    Window.GetWindow(control)!.Hide();
                    var host = ViewerTestHost.ShowForPointer(next);
                    try
                    {
                        MarkupPropertyTests.Await(next.BeginCloud());
                        Assert.Equal(Colors.Red, next.MarkupProperties.Color);
                        Assert.Equal(5, next.MarkupProperties.Thickness);
                        Assert.Equal(40, next.MarkupProperties.Opacity);
                        Assert.Equal(CloudShape.Freeform, next.MarkupProperties.Shape);
                        ViewerTestHost.Drag(host, next.PageImage, new Point(18, 18), new Point(70, 50));
                        var cloud = Assert.Single(next.CloudsOn(1));
                        Assert.Equal(CloudShape.Freeform, cloud.Shape);
                        Assert.Equal(Colors.Red, cloud.Color);
                        Assert.Equal(5, cloud.Thickness);
                        Assert.Equal(40, cloud.Opacity);
                        AssertOutline(cloud, new Point(18, 18), new Point(70, 50));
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

    private static void AssertRed(PdfViewerControl control, CloudMarkup markup)
    {
        Assert.True(CloudFigure.TryCrest(markup, out var crest));
        MarkupArrowTests.AssertRed(control, crest);
    }

    private static Point Crest(CloudMarkup markup)
    {
        Assert.True(CloudFigure.TryCrest(markup, out var crest));
        return crest;
    }

    private static void AssertOutline(CloudMarkup cloud, Point start, Point end)
    {
        Assert.Equal(CloudShape.Freeform, cloud.Shape);
        Assert.True(cloud.Points.Count >= 2);
        MarkupEditTests.AssertNear(cloud.Points[0], start);
        MarkupEditTests.AssertNear(cloud.Points[^1], end);
        MarkupEditTests.AssertNear(cloud.Start, start);
        MarkupEditTests.AssertNear(cloud.End, end);
        foreach (var point in cloud.Points)
        {
            var dx = end.X - start.X;
            var dy = end.Y - start.Y;
            var lengthSquared = (dx * dx) + (dy * dy);
            var t = (((point.X - start.X) * dx) + ((point.Y - start.Y) * dy)) / lengthSquared;
            t = Math.Clamp(t, 0, 1);
            MarkupEditTests.AssertNear(point, new Point(start.X + (t * dx), start.Y + (t * dy)));
        }
    }
}
