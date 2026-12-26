using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Common.Core;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ContinuousViewTests
{
    [Fact]
    public void Toggle_enters_continuous_mode_and_stores_offset_with_uniform_zoom()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.Equal(Visibility.Visible, ContinuousPaneView.Visibility(pane));
                Assert.Equal(Visibility.Collapsed, pane.Page.Visibility);
                Assert.IsType<ItemsControl>(ContinuousPaneView.Content(pane));
                Assert.Equal(2, ContinuousPaneView.PageCount(pane));
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(ContinuousPaneView.Offset(pane) > 0);
                Assert.Equal(2, pane.View.Page);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Position.Mode);
                Assert.Equal(2, pane.View.Position.AnchorPage);
                Assert.Equal(0, pane.View.Position.OffsetWithinPage, 3);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(Visibility.Visible, pane.Page.Visibility);
                Assert.Equal(Visibility.Collapsed, ContinuousPaneView.Visibility(pane));
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.Equal(2, pane.View.Position.AnchorPage);
                Assert.True(ContinuousPaneView.Offset(pane) > 0);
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
    public void Toggle_raises_page_changed_after_the_finished_view_mode_and_render()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                var changes = 0;
                DocumentViewMode? mode = null;
                var continuousVisible = false;
                var pageVisible = false;
                var rendered = false;
                pane.PageChanged += (_, _) =>
                {
                    changes++;
                    mode = pane.View.Mode;
                    continuousVisible = ContinuousPaneView.Visibility(pane) == Visibility.Visible;
                    pageVisible = pane.Page.Visibility == Visibility.Visible;
                    rendered = session.Pages.ContainsKey(1) && session.Pages[1].IsRendered;
                };
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(1, changes);
                Assert.Equal(DocumentViewMode.Continuous, mode);
                Assert.True(continuousVisible);
                Assert.False(pageVisible);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(2, changes);
                Assert.Equal(DocumentViewMode.SinglePage, mode);
                Assert.False(continuousVisible);
                Assert.True(pageVisible);
                Assert.True(rendered);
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
    public void Toggle_keeps_a_page_narrower_than_the_viewport_centered()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomOut();
                pane.Page.ZoomOut();
                pane.Page.ZoomOut();
                pane.Root.UpdateLayout();
                pane.Page.UpdateLayout();
                var pageWidth = session.PageSize(1).Width;
                Assert.True(pageWidth * pane.Page.Zoom() < pane.Page.RenderSize.Width);
                Assert.Equal(pageWidth / 2, pane.Page.Center().X, 1);
                AssertCenteredSinglePage(pane, session, 1);

                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.True(pageWidth * pane.View.Zoom < ContinuousPaneView.Viewport(pane).Width);
                Assert.Equal(0, ContinuousPaneView.HorizontalOffset(pane), 3);
                AssertCenteredContinuousPage(pane, session, 1);

                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                pane.Page.UpdateLayout();
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(pageWidth / 2, pane.Page.Center().X, 1);
                AssertCenteredSinglePage(pane, session, 1);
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
    public void Toggle_off_continuous_centers_a_narrow_page_on_a_mixed_width_document()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(612, 792), page => page.AddText("Wide", 72, 520, "Helvetica", 12))
                .AddPage(new PdfSize(306, 792), page => page.AddText("Narrow", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                var wideWidth = session.PageSize(1).Width;
                var narrowWidth = session.PageSize(2).Width;
                Assert.True(narrowWidth < wideWidth);
                while (narrowWidth * pane.Page.Zoom() >= pane.Page.RenderSize.Width && pane.Page.Zoom() > 0.25)
                {
                    pane.Page.ZoomOut();
                    pane.Root.UpdateLayout();
                    pane.Page.UpdateLayout();
                }

                while (wideWidth * pane.Page.Zoom() <= pane.Page.RenderSize.Width
                    && narrowWidth * pane.Page.Zoom() * 1.1 < pane.Page.RenderSize.Width
                    && pane.Page.Zoom() < 8)
                {
                    pane.Page.ZoomIn();
                    pane.Root.UpdateLayout();
                    pane.Page.UpdateLayout();
                }

                pane.Root.UpdateLayout();
                pane.Page.UpdateLayout();
                Assert.True(narrowWidth * pane.Page.Zoom() < pane.Page.RenderSize.Width);
                Assert.True(wideWidth * pane.Page.Zoom() > pane.Page.RenderSize.Width);
                Assert.Equal(narrowWidth / 2, pane.Page.Center().X, 1);
                AssertCenteredSinglePage(pane, session, 2);

                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.Equal(2, pane.View.Page);
                Assert.True(narrowWidth * pane.View.Zoom < ContinuousPaneView.Viewport(pane).Width);
                Assert.Equal(narrowWidth / 2, pane.View.Position.HorizontalOffset, 3);
                Assert.Equal(0, ContinuousPaneView.HorizontalOffset(pane), 3);
                AssertCenteredContinuousPage(pane, session, 2);

                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                pane.Page.UpdateLayout();
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(2, pane.View.Page);
                Assert.Equal(narrowWidth / 2, pane.Page.Center().X, 1);
                AssertCenteredSinglePage(pane, session, 2);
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
    public void Toggle_from_single_page_keeps_the_visible_center_of_the_current_page()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                var firstCenter = pane.Page.Center();
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.Equal(1, pane.View.Position.AnchorPage);
                Assert.True(pane.View.Position.OffsetWithinPage > 0);
                Assert.True(pane.View.Position.HorizontalOffset > 0);
                AssertVisibleCenter(pane, 1, firstCenter);

                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.SetHand(true);
                pane.Page.Press(new Point(8, 6), 1);
                pane.Page.Move(new Point(28, 46));
                pane.Page.Release(new Point(28, 46));
                var secondCenter = pane.Page.Center();
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.Equal(2, pane.View.Position.AnchorPage);
                Assert.True(pane.View.Position.OffsetWithinPage > 0);
                Assert.True(pane.View.Position.HorizontalOffset > 0);
                AssertVisibleCenter(pane, 2, secondCenter);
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
    public void Toggle_from_single_page_keeps_the_panned_horizontal_and_vertical_portion()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.SetHand(true);
                pane.Page.Press(new Point(8, 6), 1);
                pane.Page.Move(new Point(48, 56));
                pane.Page.Release(new Point(48, 56));
                var panned = pane.Page.Center();
                Assert.NotEqual(session.PageSize(1).Width / 2, panned.X);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.Equal(1, pane.View.Position.AnchorPage);
                Assert.True(pane.View.Position.OffsetWithinPage > 0);
                Assert.True(pane.View.Position.HorizontalOffset > 0);
                Assert.True(ContinuousPaneView.HorizontalOffset(pane) > 0);
                AssertVisibleCenter(pane, 1, panned);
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
    public void Toggle_from_continuous_keeps_the_visible_portion_of_the_current_page()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.SetHand(true);
                pane.Page.Press(new Point(8, 6), 1);
                pane.Page.Move(new Point(28, 46));
                pane.Page.Release(new Point(28, 46));
                var savedCenter = pane.Page.Center();
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.True(pane.View.Position.OffsetWithinPage > 0);

                pane.SetPosition(Position.Continuous(1, pane.View.Zoom, pane.View.Position.OffsetWithinPage + 36, pane.View.Position.HorizontalOffset));
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var offset = pane.View.Position.OffsetWithinPage;
                var zoom = pane.View.Zoom;
                var viewport = ContinuousPaneView.Viewport(pane);
                var expected = new Point(
                    ViewportPages.CenterX(
                        pane.View.Position.HorizontalOffset,
                        session.PageSize(1).Width,
                        viewport.Width,
                        zoom),
                    (offset + (viewport.Height / 2)) / zoom);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                pane.Page.UpdateLayout();
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(1, pane.View.Page);
                Assert.Equal(zoom, pane.Page.Zoom());
                Assert.Equal(expected.X, pane.Page.Center().X, 1);
                Assert.Equal(expected.Y, pane.Page.Center().Y, 1);
                Assert.NotEqual(0, pane.Page.Center().Y);
                Assert.NotEqual(savedCenter.Y, pane.Page.Center().Y);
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
    public void Toggle_from_continuous_stores_the_converted_view_for_a_later_page_return()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.SetHand(true);
                pane.Page.Press(new Point(8, 6), 1);
                pane.Page.Move(new Point(28, 46));
                pane.Page.Release(new Point(28, 46));
                Assert.True(pane.View.TryGet(1, out var older));
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                pane.SetPosition(Position.Continuous(1, pane.View.Zoom, pane.View.Position.OffsetWithinPage + 36, pane.View.Position.HorizontalOffset));
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                pane.Page.UpdateLayout();
                var convertedZoom = pane.Page.Zoom();
                var convertedCenter = pane.Page.Center();
                Assert.True(pane.View.TryGet(1, out var stored));
                Assert.Equal(1, stored.Page);
                Assert.Equal(convertedZoom, stored.Scale);
                Assert.Equal(convertedCenter.X, stored.Center.X, 1);
                Assert.Equal(convertedCenter.Y, stored.Center.Y, 1);
                Assert.NotEqual(older.Center.Y, stored.Center.Y);
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                pane.Page.UpdateLayout();
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(1, pane.View.Page);
                Assert.Equal(convertedZoom, pane.Page.Zoom());
                Assert.Equal(convertedCenter.X, pane.Page.Center().X, 1);
                Assert.Equal(convertedCenter.Y, pane.Page.Center().Y, 1);
                Assert.NotEqual(older.Center.Y, pane.Page.Center().Y);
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
    public void FitWidth_fits_continuous_width_after_the_page_has_been_zoomed()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                pane.ZoomIn();
                var zoomed = pane.View.Zoom;
                var changes = 0;
                var fittedWhenRaised = false;
                pane.PageChanged += (_, _) =>
                {
                    changes++;
                    var fittedWidth = session.PageSize(pane.View.Page).Width * pane.View.Zoom;
                    fittedWhenRaised = Math.Abs(ContinuousPaneView.Viewport(pane).Width - fittedWidth) < 0.001;
                };
                pane.FitWidth(session);
                ViewerTestHost.Await(pane.Ready);
                var width = session.PageSize(pane.View.Page).Width;
                Assert.True(ContinuousPaneView.Viewport(pane).Width > 0);
                Assert.NotEqual(zoomed, pane.View.Zoom);
                Assert.Equal(ContinuousPaneView.Viewport(pane).Width, width * pane.View.Zoom, 3);
                Assert.Equal(1, changes);
                Assert.True(fittedWhenRaised);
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
    public void ShowOneFullPage_from_continuous_raises_page_changed_after_the_page_is_fitted_and_rendered()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ZoomIn();
                var changes = 0;
                DocumentViewMode? mode = null;
                var pageVisible = false;
                var rendered = false;
                var fitted = false;
                pane.PageChanged += (_, _) =>
                {
                    changes++;
                    mode = pane.View.Mode;
                    pageVisible = pane.Page.Visibility == Visibility.Visible;
                    rendered = session.Pages.ContainsKey(2) && session.Pages[2].IsRendered;
                    var size = session.PageSize(2);
                    var zoom = pane.Page.Zoom();
                    var fittedWidth = zoom * size.Width;
                    var fittedHeight = zoom * size.Height;
                    fitted = fittedWidth <= pane.Page.RenderSize.Width + 1
                        && fittedHeight <= pane.Page.RenderSize.Height + 1
                        && (Math.Abs(fittedWidth - pane.Page.RenderSize.Width) < 1.5
                            || Math.Abs(fittedHeight - pane.Page.RenderSize.Height) < 1.5);
                };
                pane.ShowOneFullPage();
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(1, changes);
                Assert.Equal(DocumentViewMode.SinglePage, mode);
                Assert.True(pageVisible);
                Assert.True(rendered);
                Assert.True(fitted);
                Assert.Equal(2, pane.View.Page);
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
    public void SetPosition_clamps_an_offset_past_the_bottom_of_the_page()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var zoom = pane.View.Zoom;
                var pageHeight = session.PageSize(1).Height * zoom;
                pane.SetPosition(Position.Continuous(1, zoom, pageHeight + 80, 0));
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(1, pane.View.Position.AnchorPage);
                Assert.Equal(pageHeight, pane.View.Position.OffsetWithinPage, 3);
                var bottom = ViewportPages.OffsetOf(
                    ContinuousPaneView.PageIds(pane),
                    ContinuousPaneView.Sizes(pane),
                    1,
                    pageHeight,
                    zoom,
                    ContinuousPaneView.Gap(pane));
                Assert.Equal(bottom, ContinuousPaneView.Offset(pane), 1);
                Assert.True(ContinuousPaneView.Offset(pane) < bottom + 80);
                pane.SetPosition(Position.Continuous(1, zoom, -24, 0));
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(0, pane.View.Position.OffsetWithinPage, 3);
                Assert.True(ContinuousPaneView.Offset(pane) < 1);
                var pastBottom = pageHeight + 4;
                ContinuousPaneView.ScrollTo(pane, pastBottom);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(2, pane.View.Position.AnchorPage);
                Assert.Equal(0, pane.View.Position.OffsetWithinPage, 3);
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
    public void SetPosition_stores_the_continuous_position_it_was_given()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(Visibility.Collapsed, pane.Page.Visibility);
                var given = Position.Continuous(2, 1.25, 12, 28);
                pane.SetPosition(given);
                Assert.Equal(given, pane.View.Position);
                pane.Root.Measure(new Size(220, 280));
                pane.Root.Arrange(new Rect(0, 0, 220, 280));
                ContinuousPaneView.Measure(pane, new Size(220, 280));
                ContinuousPaneView.Arrange(pane, new Rect(0, 0, 220, 280));
                var resized = Position.Continuous(1, 1.1, 8, 16);
                pane.SetPosition(resized);
                Assert.Equal(resized, pane.View.Position);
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
    public void SetPosition_is_the_only_continuous_writer_and_history_restore_uses_it()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Show(session, 1, record: true);
                ViewerTestHost.Await(pane.Ready);
                var first = pane.Read();
                pane.Show(session, 2, record: true);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(2, pane.View.Position.AnchorPage);
                Assert.True(pane.History.TryPrevious(out var state));
                Assert.Equal(first, state);
                Assert.Equal(DocumentViewMode.Continuous, state.Mode);
                pane.Restore(session, state);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.Equal(1, pane.View.Position.AnchorPage);
                Assert.Equal(Visibility.Visible, ContinuousPaneView.Visibility(pane));
                Assert.Equal(Visibility.Collapsed, pane.Page.Visibility);
                Assert.True(ContinuousPaneView.Offset(pane) < 1);
                pane.SetPosition(Position.Continuous(2, pane.View.Zoom, 12, 0));
                Assert.Equal(2, pane.View.Position.AnchorPage);
                Assert.Equal(12, pane.View.Position.OffsetWithinPage, 3);
                Assert.True(ContinuousPaneView.Offset(pane) > 0);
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
    public void History_restore_of_a_single_page_entry_leaves_continuous_and_places_the_restored_view()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.ZoomIn();
                pane.Page.SetHand(true);
                pane.Page.Press(new Point(8, 6), 1);
                pane.Page.Move(new Point(28, 46));
                pane.Page.Release(new Point(28, 46));
                var historical = pane.Read();
                Assert.Equal(DocumentViewMode.SinglePage, historical.Mode);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Show(session, 2, record: true);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.Equal(Visibility.Visible, ContinuousPaneView.Visibility(pane));
                Assert.Equal(Visibility.Collapsed, pane.Page.Visibility);
                pane.Restore(session, historical);
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                pane.Page.UpdateLayout();
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(Visibility.Visible, pane.Page.Visibility);
                Assert.Equal(Visibility.Collapsed, ContinuousPaneView.Visibility(pane));
                Assert.False(ContinuousPaneView.HasView(pane));
                Assert.Equal(historical.Page, pane.View.Page);
                Assert.Equal(historical.Zoom, pane.Page.Zoom());
                Assert.Equal(historical.Center.X, pane.Page.Center().X, 1);
                Assert.Equal(historical.Center.Y, pane.Page.Center().Y, 1);
                Assert.Equal(historical, pane.Read());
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
    public void History_restore_of_a_continuous_entry_enters_continuous_and_applies_the_restored_anchor()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Show(session, 1, record: true);
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                pane.SetPosition(Position.Continuous(1, pane.View.Zoom, 24, 0));
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var historical = pane.Read();
                Assert.Equal(DocumentViewMode.Continuous, historical.Mode);
                Assert.Equal(1, historical.AnchorPage);
                Assert.Equal(24, historical.OffsetWithinPage, 3);
                pane.Show(session, 2, record: true);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(Visibility.Visible, pane.Page.Visibility);
                Assert.Equal(Visibility.Collapsed, ContinuousPaneView.Visibility(pane));
                pane.Restore(session, historical);
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.Equal(DocumentViewMode.Continuous, pane.View.Mode);
                Assert.Equal(Visibility.Visible, ContinuousPaneView.Visibility(pane));
                Assert.Equal(Visibility.Collapsed, pane.Page.Visibility);
                Assert.True(ContinuousPaneView.HasView(pane));
                Assert.Equal(historical.AnchorPage, pane.View.Position.AnchorPage);
                Assert.Equal(historical.Zoom, pane.View.Zoom);
                Assert.Equal(historical.OffsetWithinPage, pane.View.Position.OffsetWithinPage, 1);
                Assert.Equal(historical, pane.Read());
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
    public void Recycled_continuous_visual_releases_the_previous_clip_and_surface()
    {
        ViewerTestHost.RunSta(() =>
        {
            var visual = new ContinuousPageVisual();
            visual.Measure(new Size(200, 240));
            visual.Arrange(new Rect(0, 0, 200, 240));
            visual.Show(1, new Size(200, 240), 1, 0, 0);
            var image = SampleClip();
            var surface = new PageSurface();
            visual.ApplyClip(image, new Rect(0, 0, 40, 40));
            visual.ApplySurface(surface);
            Assert.Same(image, visual.ClipImage);
            Assert.Same(surface, visual.Surface);

            visual.Show(2, new Size(200, 240), 1, 0, 0);
            Assert.Equal(2, visual.Page);
            Assert.Null(visual.ClipImage);
            Assert.Null(visual.Surface);
        });
    }

    [Fact]
    public void Scrolling_a_long_continuous_document_clips_only_the_pages_in_the_viewport()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 40; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);

                var firstClips = ContinuousPaneView.VisibleClips(pane);
                Assert.NotEmpty(firstClips);
                Assert.All(firstClips, clip => Assert.InRange(clip.Page, 1, 3));
                Assert.DoesNotContain(firstClips, clip => clip.Page >= 10);
                Assert.NotNull(PageVisual(pane, 1).ClipImage);
                Assert.NotNull(PageVisual(pane, 1).Surface);
                AssertNoClip(pane, 20);
                AssertNoClip(pane, 40);

                pane.Show(session, 40, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);

                var lastClips = ContinuousPaneView.VisibleClips(pane);
                Assert.NotEmpty(lastClips);
                Assert.All(lastClips, clip => Assert.InRange(clip.Page, 38, 40));
                Assert.DoesNotContain(lastClips, clip => clip.Page <= 10);
                Assert.NotNull(PageVisual(pane, 40).ClipImage);
                Assert.NotNull(PageVisual(pane, 40).Surface);
                AssertNoClip(pane, 1);
                AssertNoClip(pane, 20);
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
    public void Scrolling_a_long_continuous_document_keeps_the_clip_of_a_newly_realized_page()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 40; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                Assert.NotNull(PageVisual(pane, 1).ClipImage);

                pane.Show(session, 40, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var realized = PageVisual(pane, 40);
                var clip = realized.ClipImage;
                var surface = realized.Surface;
                Assert.NotNull(clip);
                Assert.NotNull(surface);

                ContinuousPaneView.ScrollTo(pane, ContinuousPaneView.Offset(pane));
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                ContinuousPaneView.UpdatePages(pane);
                Assert.Same(clip, PageVisual(pane, 40).ClipImage);
                Assert.Same(surface, PageVisual(pane, 40).Surface);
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
    public void Realize_does_not_clear_a_recycled_visual_clip_of_its_new_page()
    {
        ViewerTestHost.RunSta(() =>
        {
            var items = new List<ContinuousPageItem>();
            for (var page = 1; page <= 40; page++)
            {
                items.Add(new ContinuousPageItem(page, new Size(200, 240)));
            }

            var continuous = new ContinuousPresentation();
            var window = new Window
            {
                Width = 420,
                Height = 540,
                ShowInTaskbar = false,
                Content = continuous.Scroll
            };
            try
            {
                window.Show();
                window.UpdateLayout();
                continuous.Show(items, 1, 0);
                window.UpdateLayout();
                continuous.Scroll.UpdateLayout();
                continuous.Pages.UpdateLayout();

                var image = SampleClip();
                foreach (var clip in continuous.VisibleClips())
                {
                    continuous.ApplyClip(new PageClipImage(clip.Page, image, clip.Bounds));
                }

                var offset = ViewportPages.OffsetOf(
                    continuous.PageIds,
                    continuous.Sizes,
                    20,
                    0,
                    continuous.Zoom,
                    continuous.Gap);
                continuous.ScrollTo(0, offset);
                window.UpdateLayout();
                continuous.Scroll.UpdateLayout();
                continuous.Pages.UpdateLayout();
                foreach (var clip in continuous.VisibleClips())
                {
                    continuous.ApplyClip(new PageClipImage(clip.Page, image, clip.Bounds));
                }

                var visible = continuous.VisibleClips();
                Assert.NotEmpty(visible);
                var page = visible[0].Page;
                var visual = ContinuousPaneView.FindVisual(continuous.Pages, page);
                Assert.NotNull(visual);
                Assert.Same(image, visual.ClipImage);

                var shownField = typeof(ContinuousPresentation).GetField(
                    "_shown",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.NotNull(shownField);
                var shown = (Dictionary<int, ContinuousPageVisual>)shownField.GetValue(continuous)!;
                shown[1] = visual;

                continuous.ScrollTo(0, offset);
                window.UpdateLayout();
                continuous.Scroll.UpdateLayout();
                Assert.Same(image, visual.ClipImage);
                Assert.Same(image, ContinuousPaneView.FindVisual(continuous.Pages, page)!.ClipImage);
            }
            finally
            {
                window.Content = null;
                window.Close();
            }
        });
    }

    [Fact]
    public void Continuous_scroll_lookup_does_not_scan_every_page_item()
    {
        ViewerTestHost.RunSta(() =>
        {
            var items = new CountingPageItems(40);
            var continuous = new ContinuousPresentation();
            var window = new Window
            {
                Width = 420,
                Height = 540,
                ShowInTaskbar = false,
                Content = continuous.Scroll
            };
            try
            {
                window.Show();
                window.UpdateLayout();
                continuous.Show(items, 1, 0);
                window.UpdateLayout();
                continuous.Scroll.UpdateLayout();
                continuous.Pages.UpdateLayout();
                items.Reset();

                var offset = ViewportPages.OffsetOf(
                    continuous.PageIds,
                    continuous.Sizes,
                    20,
                    0,
                    continuous.Zoom,
                    continuous.Gap);
                continuous.ScrollTo(0, offset);
                window.UpdateLayout();
                continuous.Scroll.UpdateLayout();
                continuous.Pages.UpdateLayout();
                Assert.Equal(0, items.Enumerations);
                Assert.Contains(continuous.VisibleClips(), clip => clip.Page == 20);
            }
            finally
            {
                window.Content = null;
                window.Close();
            }
        });
    }

    [Fact]
    public void Scrolling_a_continuous_page_off_screen_releases_its_clip_and_surface_so_trim_can_reclaim_them()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 12; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var first = PageVisual(pane, 1);
                Assert.NotNull(first.ClipImage);
                Assert.NotNull(first.Surface);
                Assert.Same(session.Pages[1], first.Surface);

                for (var page = 2; page <= 12; page++)
                {
                    pane.Show(session, page, record: false);
                    ViewerTestHost.Await(pane.Ready);
                }

                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var released = PageVisual(pane, 1);
                Assert.Null(released.ClipImage);
                Assert.Null(released.Surface);
                Assert.False(session.Pages.ContainsKey(1));
                var last = PageVisual(pane, 12);
                Assert.NotNull(last.ClipImage);
                Assert.NotNull(last.Surface);
                Assert.True(session.Pages.ContainsKey(12));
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
    public void Unrelated_window_layout_does_not_release_an_off_screen_continuous_clip()
    {
        ViewerTestHost.RunSta(() =>
        {
            var visual = new ContinuousPageVisual();
            var stack = new StackPanel();
            stack.Children.Add(visual);
            stack.Children.Add(new Border { Width = 200, Height = 2000 });
            var scroll = new ScrollViewer
            {
                Width = 400,
                Height = 500,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = stack
            };
            var window = new Window
            {
                Width = 420,
                Height = 540,
                ShowInTaskbar = false,
                Content = scroll
            };
            try
            {
                window.Show();
                window.UpdateLayout();
                visual.Show(1, new Size(200, 240), 1, 0, 0);
                var image = SampleClip();
                var surface = new PageSurface();
                visual.ApplyClip(image, new Rect(0, 0, 40, 40));
                visual.ApplySurface(surface);
                Assert.Same(image, visual.ClipImage);
                Assert.Same(surface, visual.Surface);

                scroll.ScrollToVerticalOffset(800);
                window.UpdateLayout();
                stack.Children.Add(new Border { Width = 10, Height = 10 });
                window.UpdateLayout();
                Assert.Same(image, visual.ClipImage);
                Assert.Same(surface, visual.Surface);

                visual.Show(1, new Size(200, 240), 1, 0, 0);
                Assert.Null(visual.ClipImage);
                Assert.Null(visual.Surface);
            }
            finally
            {
                window.Content = null;
                window.Close();
            }
        });
    }

    [Fact]
    public void DropTab_of_the_last_continuous_tab_hides_the_view_and_releases_its_clips()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.AddTab(session);
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var visual = PageVisual(pane, 1);
                Assert.NotNull(visual.ClipImage);
                Assert.NotNull(visual.Surface);
                Assert.True(ContinuousPaneView.HasView(pane));
                Assert.Equal(Visibility.Visible, ContinuousPaneView.Visibility(pane));

                CloseTab(pane, session);

                Assert.Null(pane.Session);
                Assert.Equal(0, pane.TabCount());
                Assert.Equal(Visibility.Collapsed, ContinuousPaneView.Visibility(pane));
                Assert.False(ContinuousPaneView.HasView(pane));
                Assert.Equal(0, ContinuousPaneView.PageCount(pane));
                Assert.Null(visual.ClipImage);
                Assert.Null(visual.Surface);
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
    public void DropTab_of_the_active_continuous_tab_hides_continuous_before_the_next_tab_is_shown()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .Save(firstPath);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(secondPath);
            ViewerTestHost.RunSta(() =>
            {
                using var first = new DocumentSession();
                using var second = new DocumentSession();
                ViewerTestHost.Open(first, firstPath);
                ViewerTestHost.Open(second, secondPath);
                var pane = LaidOutPane();
                pane.AddTab(first);
                pane.AddTab(second);
                pane.Show(first, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Show(second, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var visual = PageVisual(pane, 1);
                Assert.NotNull(visual.ClipImage);
                Assert.NotNull(visual.Surface);
                Assert.Same(second, pane.Session);

                CloseTab(pane, second);

                Assert.Same(first, pane.Session);
                Assert.Equal(1, pane.TabCount());
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(Visibility.Visible, pane.Page.Visibility);
                Assert.Equal(Visibility.Collapsed, ContinuousPaneView.Visibility(pane));
                Assert.False(ContinuousPaneView.HasView(pane));
                Assert.Equal(0, ContinuousPaneView.PageCount(pane));
                Assert.Null(visual.ClipImage);
                Assert.Null(visual.Surface);
            });
        }
        finally
        {
            if (File.Exists(firstPath))
            {
                File.Delete(firstPath);
            }

            if (File.Exists(secondPath))
            {
                File.Delete(secondPath);
            }
        }
    }

    [Fact]
    public void Forget_of_the_showing_continuous_session_hides_the_view_and_releases_its_clips()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.AddTab(session);
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var visual = PageVisual(pane, 1);
                Assert.NotNull(visual.ClipImage);
                Assert.NotNull(visual.Surface);

                pane.Forget(session);

                Assert.Null(pane.Session);
                Assert.Equal(0, pane.TabCount());
                Assert.Equal(Visibility.Collapsed, ContinuousPaneView.Visibility(pane));
                Assert.False(ContinuousPaneView.HasView(pane));
                Assert.Equal(0, ContinuousPaneView.PageCount(pane));
                Assert.Null(visual.ClipImage);
                Assert.Null(visual.Surface);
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
    public void Leaving_continuous_mode_abandons_held_surfaces_and_releases_their_drawings()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var held = PageVisual(pane, 1).Surface;
                Assert.NotNull(held);

                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);

                Assert.False(held.IsRendered);
                Assert.Empty(held.Content.Children);
                Assert.False(held.IsBitmap);
                Assert.True(session.Pages.ContainsKey(1));
                Assert.True(session.Pages[1].IsRendered);
                Assert.NotSame(held, session.Pages[1]);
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
    public void Switching_tabs_releases_the_outgoing_continuous_holds_before_the_new_tab_is_shown()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(firstPath);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Other", 72, 520, "Helvetica", 12))
                .Save(secondPath);
            ViewerTestHost.RunSta(() =>
            {
                using var first = new DocumentSession();
                using var second = new DocumentSession();
                ViewerTestHost.Open(first, firstPath);
                ViewerTestHost.Open(second, secondPath);
                var pane = LaidOutPane();
                pane.AddTab(first);
                pane.AddTab(second);
                pane.Show(first, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                pane.Root.UpdateLayout();
                ContinuousPaneView.UpdateLayout(pane);
                var visual = PageVisual(pane, 1);
                var held = visual.Surface;
                Assert.NotNull(visual.ClipImage);
                Assert.NotNull(held);

                pane.Select(second);
                ViewerTestHost.Await(pane.Ready);

                Assert.Same(second, pane.Session);
                Assert.False(held.IsRendered);
                Assert.Empty(held.Content.Children);
                Assert.False(held.IsBitmap);
                Assert.False(first.Pages.ContainsKey(1));
                Assert.Null(visual.ClipImage);
                Assert.Null(visual.Surface);
                Assert.True(second.Pages.ContainsKey(1));
                Assert.True(second.Pages[1].IsRendered);
            });
        }
        finally
        {
            if (File.Exists(firstPath))
            {
                File.Delete(firstPath);
            }

            if (File.Exists(secondPath))
            {
                File.Delete(secondPath);
            }
        }
    }

    [Fact]
    public void Switching_tabs_abandons_the_outgoing_single_page_surface()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .Save(firstPath);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(secondPath);
            ViewerTestHost.RunSta(() =>
            {
                using var first = new DocumentSession();
                using var second = new DocumentSession();
                ViewerTestHost.Open(first, firstPath);
                ViewerTestHost.Open(second, secondPath);
                var pane = LaidOutPane();
                pane.AddTab(first);
                pane.AddTab(second);
                pane.Show(first, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                var held = first.Pages[1];
                Assert.True(held.IsRendered);
                Assert.NotEmpty(held.Content.Children);

                pane.Select(second);
                ViewerTestHost.Await(pane.Ready);

                Assert.Same(second, pane.Session);
                Assert.False(held.IsRendered);
                Assert.Empty(held.Content.Children);
                Assert.False(held.IsBitmap);
                Assert.False(first.Pages.ContainsKey(1));
                Assert.True(second.Pages.ContainsKey(1));
                Assert.True(second.Pages[1].IsRendered);
            });
        }
        finally
        {
            if (File.Exists(firstPath))
            {
                File.Delete(firstPath);
            }

            if (File.Exists(secondPath))
            {
                File.Delete(secondPath);
            }
        }
    }

    [Fact]
    public void Clip_render_returns_a_smaller_bitmap_than_the_full_page()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var pdf = File.ReadAllBytes(path);
            var full = PageBitmap.Render(pdf, 1, BitmapDpi.Default);
            var clip = PageBitmap.RenderClip(pdf, 1, BitmapDpi.Default, new Rect(0, 0, full.Size.Width, full.Size.Height / 4));
            Assert.True(clip.Image.PixelHeight < full.Image.PixelHeight);
            Assert.True(clip.Clip.Height < full.Size.Height);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static ContinuousPageVisual PageVisual(DocumentPane pane, int page)
    {
        return ContinuousPaneView.Visual(pane, page)
            ?? throw new InvalidOperationException("The continuous page visual is missing.");
    }

    private static void AssertNoClip(DocumentPane pane, int page)
    {
        var visual = ContinuousPaneView.Visual(pane, page);
        if (visual is null)
        {
            return;
        }

        Assert.Null(visual.ClipImage);
        Assert.Null(visual.Surface);
    }

    private static BitmapSource SampleClip()
    {
        var image = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null, new byte[16], 8);
        image.Freeze();
        return image;
    }

    private static void CloseTab(DocumentPane pane, DocumentSession session)
    {
        pane.Root.UpdateLayout();
        var strip = TabStrip(pane);
        strip.UpdateLayout();
        for (var index = 0; index < pane.TabCount(); index++)
        {
            if (!ReferenceEquals(pane.SessionAt(index), session))
            {
                continue;
            }

            var item = Assert.IsType<TabItem>(strip.Items[index]);
            item.ApplyTemplate();
            item.UpdateLayout();
            Assert.IsType<Button>(FindCloseButton(item)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return;
        }

        throw new InvalidOperationException("The pane has no tab for that session.");
    }

    private static TabControl TabStrip(DocumentPane pane)
    {
        foreach (UIElement child in pane.Root.Children)
        {
            if (child is TabControl tabs)
            {
                return tabs;
            }
        }

        throw new InvalidOperationException("The pane has no tab strip.");
    }

    private static Button? FindCloseButton(DependencyObject root)
    {
        if (root is Button button)
        {
            return button;
        }

        var children = VisualTreeHelper.GetChildrenCount(root);
        for (var childIndex = 0; childIndex < children; childIndex++)
        {
            if (FindCloseButton(VisualTreeHelper.GetChild(root, childIndex)) is Button found)
            {
                return found;
            }
        }

        return null;
    }

    private static DocumentPane LaidOutPane()
    {
        var page = new SurfacePageView();
        var root = new Grid();
        root.Children.Add(page);
        root.Measure(new Size(400, 500));
        root.Arrange(new Rect(0, 0, 400, 500));
        page.Measure(new Size(400, 500));
        page.Arrange(new Rect(0, 0, 400, 500));
        var store = new UIPersistence(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json"));
        var pane = new DocumentPane(root, page, new DocumentViewPersistence(store, DocumentViewPersistence.Primary));
        root.Measure(new Size(400, 500));
        root.Arrange(new Rect(0, 0, 400, 500));
        return pane;
    }

    private static void AssertVisibleCenter(DocumentPane pane, int page, Point expectedCenter)
    {
        var zoom = pane.View.Zoom;
        var pageTop = ViewportPages.OffsetOf(
            ContinuousPaneView.PageIds(pane),
            ContinuousPaneView.Sizes(pane),
            page,
            0,
            zoom,
            ContinuousPaneView.Gap(pane));
        var pageWidth = 0d;
        for (var index = 0; index < ContinuousPaneView.PageIds(pane).Count && index < ContinuousPaneView.Sizes(pane).Count; index++)
        {
            if (ContinuousPaneView.PageIds(pane)[index] == page)
            {
                pageWidth = ContinuousPaneView.Sizes(pane)[index].Width;
                break;
            }
        }

        var visibleCenterX = ViewportPages.CenterX(
            pane.View.Position.HorizontalOffset,
            pageWidth,
            ContinuousPaneView.Viewport(pane).Width,
            zoom);
        var visibleCenterY = (ContinuousPaneView.Offset(pane) + (ContinuousPaneView.Viewport(pane).Height / 2) - pageTop) / zoom;
        Assert.Equal(expectedCenter.X, visibleCenterX, 1);
        Assert.Equal(expectedCenter.Y, visibleCenterY, 1);
    }

    private static void AssertCenteredSinglePage(DocumentPane pane, DocumentSession session, int page)
    {
        var size = session.PageSize(page);
        var zoom = pane.Page.Zoom();
        var camera = pane.Page.Camera();
        Assert.Equal((pane.Page.RenderSize.Width - (size.Width * zoom)) / 2, camera.PanX, 1);
    }

    private static void AssertCenteredContinuousPage(DocumentPane pane, DocumentSession session, int page)
    {
        var visual = PageVisual(pane, page);
        var zoom = pane.View.Zoom;
        var pageWidth = session.PageSize(page).Width * zoom;
        var bounds = ContinuousPaneView.Bounds(pane, visual, pageWidth, session.PageSize(page).Height * zoom);
        var left = bounds.X;
        var right = ContinuousPaneView.Viewport(pane).Width - (bounds.X + pageWidth);
        Assert.Equal(left, right, 1);
        Assert.True(left > 1);
    }

    private sealed class CountingPageItems : IReadOnlyList<ContinuousPageItem>
    {
        private readonly ContinuousPageItem[] _items;

        public CountingPageItems(int count)
        {
            _items = new ContinuousPageItem[count];
            for (var index = 0; index < count; index++)
            {
                _items[index] = new ContinuousPageItem(index + 1, new Size(200, 240));
            }
        }

        public int Enumerations { get; private set; }

        public ContinuousPageItem this[int index] => _items[index];

        public int Count => _items.Length;

        public void Reset()
        {
            Enumerations = 0;
        }

        public IEnumerator<ContinuousPageItem> GetEnumerator()
        {
            Enumerations++;
            return ((IEnumerable<ContinuousPageItem>)_items).GetEnumerator();
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
