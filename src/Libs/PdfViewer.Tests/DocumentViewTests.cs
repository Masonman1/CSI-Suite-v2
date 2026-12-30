using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class DocumentViewTests
{
    [Fact]
    public void Show_after_load_paints_page_one_without_a_pre_render()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Await(session.LoadAsync(path));
                Assert.Empty(session.Pages);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(session.Pages.ContainsKey(1));
                Assert.True(session.Pages[1].IsRendered);
                Assert.NotEmpty(session.Pages[1].Content.Children);
                Assert.Equal(1, pane.View.Page);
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
    public void Pane_owns_document_view_state()
    {
        ViewerTestHost.RunSta(() =>
        {
            var pane = LaidOutPane();
            Assert.Equal(0, pane.View.Page);
            Assert.False(pane.View.TryGet(1, out _));
            var state = new PageViewState(1, 1.5, new Point(10, 20));
            pane.SetPosition(Position.SinglePage(state.Page, state.Scale, state.Center, 0));
            pane.View.Write(state);
            Assert.Equal(1, pane.View.Page);
            Assert.Equal(1.5, pane.View.Zoom);
            Assert.Equal(new Point(10, 20), pane.View.Center);
            Assert.True(pane.View.TryGet(1, out var saved));
            Assert.Equal(state, saved);
            pane.View.Clear();
            Assert.Equal(0, pane.View.Page);
            Assert.False(pane.View.TryGet(1, out _));
        });
    }

    [Fact]
    public void SetPosition_stores_the_single_page_position_it_was_given()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                var given = Position.SinglePage(1, 1.25, new Point(80, 90), 80);
                pane.SetPosition(given);
                Assert.Equal(given, pane.View.Position);
                pane.Page.Visibility = Visibility.Collapsed;
                var collapsed = Position.SinglePage(1, 1.5, new Point(30, 40), 30);
                pane.SetPosition(collapsed);
                Assert.Equal(collapsed, pane.View.Position);
                pane.Page.Visibility = Visibility.Visible;
                pane.Root.Measure(new Size(220, 280));
                pane.Root.Arrange(new Rect(0, 0, 220, 280));
                pane.Page.Measure(new Size(220, 280));
                pane.Page.Arrange(new Rect(0, 0, 220, 280));
                var resized = Position.SinglePage(1, 1.1, new Point(12, 18), 12);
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
    public void SetPosition_is_the_only_single_page_writer_and_fit_width_uses_it()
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
                pane.Show(session, 1, record: true);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(DocumentViewMode.SinglePage, pane.View.Mode);
                Assert.Equal(1, pane.View.Position.Page);
                Assert.Equal(pane.Page.Zoom(), pane.View.Zoom);
                Assert.Equal(pane.Page.Center().X, pane.View.Center.X, 3);
                Assert.Equal(pane.Page.Center().Y, pane.View.Center.Y, 3);
                pane.FitWidth(session);
                var width = session.PageSize(1).Width;
                Assert.Equal(pane.Page.RenderSize.Width, width * pane.Page.Zoom(), 3);
                Assert.Equal(pane.Page.Zoom(), pane.View.Zoom);
                Assert.Equal(pane.Page.Center().X, pane.View.Center.X, 3);
                Assert.Equal(pane.Page.Center().Y, pane.View.Center.Y, 3);
                Assert.True(pane.View.TryGet(1, out var fittedWidth));
                Assert.Equal(pane.Page.Zoom(), fittedWidth.Scale);
                Assert.Equal(pane.Page.Center().X, fittedWidth.Center.X, 3);
                Assert.Equal(pane.Page.Center().Y, fittedWidth.Center.Y, 3);
                var afterFit = pane.Read();
                pane.SetPosition(Position.SinglePage(1, 1.25, pane.View.Center, pane.View.Position.HorizontalOffset));
                Assert.Equal(1.25, pane.Page.Zoom());
                Assert.Equal(1.25, pane.View.Zoom);
                pane.ZoomIn();
                Assert.True(pane.View.TryGet(1, out var saved));
                Assert.True(pane.History.TryPrevious(out var previous));
                Assert.Equal(afterFit, previous);
                pane.Restore(session, previous);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(afterFit.Zoom, pane.Page.Zoom());
                Assert.Equal(afterFit.Center.X, pane.Page.Center().X, 3);
                Assert.Equal(afterFit.Center.Y, pane.Page.Center().Y, 3);
                Assert.True(pane.View.TryGet(1, out var after));
                Assert.Equal(saved, after);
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
    public void FitWidth_fits_the_current_page_after_it_has_been_shown_panned_or_zoomed()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomIn();
                pane.Page.SetHand(true);
                pane.Page.Press(new Point(8, 6), 1);
                pane.Page.Move(new Point(28, 26));
                pane.Page.Release(new Point(28, 26));
                Assert.True(pane.View.TryGet(1, out var saved));
                pane.FitWidth(session);
                var width = session.PageSize(1).Width;
                Assert.Equal(pane.Page.RenderSize.Width, width * pane.Page.Zoom(), 3);
                Assert.Equal(pane.Page.Zoom(), pane.View.Zoom);
                Assert.True(pane.View.TryGet(1, out var fitted));
                Assert.NotEqual(saved, fitted);
                Assert.Equal(pane.Page.Zoom(), fitted.Scale);
                Assert.Equal(pane.Page.Center().X, fitted.Center.X, 3);
                Assert.Equal(pane.Page.Center().Y, fitted.Center.Y, 3);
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
    public void FitWidth_raises_page_changed_after_the_fitted_zoom()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomIn();
                var changes = 0;
                var zoom = 0d;
                pane.PageChanged += (_, _) =>
                {
                    changes++;
                    zoom = pane.Page.Zoom();
                };
                pane.FitWidth(session);
                ViewerTestHost.Await(pane.Ready);
                var width = session.PageSize(1).Width;
                Assert.Equal(1, changes);
                Assert.Equal(pane.Page.RenderSize.Width, width * zoom, 3);
                Assert.Equal(zoom, pane.Page.Zoom());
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
    public void ShowOneFullPage_raises_page_changed_after_the_page_is_fitted()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomIn();
                pane.Page.SetHand(true);
                pane.Page.Press(new Point(8, 6), 1);
                pane.Page.Move(new Point(28, 26));
                pane.Page.Release(new Point(28, 26));
                var changes = 0;
                var fitted = false;
                pane.PageChanged += (_, _) =>
                {
                    changes++;
                    var size = session.PageSize(1);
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
                Assert.True(fitted);
                AssertFitted(pane, session, 1);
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
    public void ShowFitted_fits_the_current_page_after_it_has_been_shown_panned_or_zoomed()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Page.ZoomIn();
                pane.Page.SetHand(true);
                pane.Page.Press(new Point(8, 6), 1);
                pane.Page.Move(new Point(28, 26));
                pane.Page.Release(new Point(28, 26));
                Assert.True(pane.View.TryGet(1, out var saved));
                pane.ShowFitted(session);
                AssertFitted(pane, session, 1);
                Assert.True(pane.View.TryGet(1, out var fitted));
                Assert.NotEqual(saved, fitted);
                Assert.Equal(pane.Page.Zoom(), fitted.Scale);
                Assert.Equal(pane.Page.Center().X, fitted.Center.X, 3);
                Assert.Equal(pane.Page.Center().Y, fitted.Center.Y, 3);
                var size = session.PageSize(1);
                Assert.Equal(size.Width / 2, fitted.Center.X, 3);
                Assert.Equal(size.Height / 2, fitted.Center.Y, 3);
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
    public void ApplyView_fits_and_writes_state_when_none_exists()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ApplyView(session);
                AssertFitted(pane, session, 1);
                Assert.True(pane.View.TryGet(1, out var state));
                Assert.Equal(1, state.Page);
                Assert.Equal(pane.Page.Zoom(), state.Scale);
                var size = session.PageSize(1);
                Assert.Equal(size.Width / 2, state.Center.X, 3);
                Assert.Equal(size.Height / 2, state.Center.Y, 3);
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
    public void ApplyView_restores_saved_scale_and_center()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                var size = session.PageSize(1);
                var saved = new PageViewState(1, 1.25, new Point(size.Width / 2, size.Height / 2));
                pane.View.Write(saved);
                pane.ApplyView(session);
                Assert.Equal(saved.Scale, pane.Page.Zoom());
                Assert.Equal(saved.Center.X, pane.Page.Center().X, 3);
                Assert.Equal(saved.Center.Y, pane.Page.Center().Y, 3);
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
    public void Pan_and_zoom_write_view_state()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(pane.View.TryGet(1, out var saved));
                pane.Page.ZoomIn();
                pane.Page.SetHand(true);
                pane.Page.Press(new Point(8, 6), 1);
                pane.Page.Move(new Point(28, 26));
                pane.Page.Release(new Point(28, 26));
                Assert.True(pane.View.TryGet(1, out var after));
                Assert.NotEqual(saved, after);
                Assert.Equal(pane.Page.Zoom(), after.Scale);
                Assert.Equal(pane.Page.Center().X, after.Center.X, 3);
                Assert.Equal(pane.Page.Center().Y, after.Center.Y, 3);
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
    public void ApplyView_on_page_change_fits_a_new_page_and_restores_a_saved_page()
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
                pane.Page.SetHand(true);
                pane.Page.Press(new Point(8, 6), 1);
                pane.Page.Move(new Point(28, 26));
                pane.Page.Release(new Point(28, 26));
                Assert.True(pane.View.TryGet(1, out var first));
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                AssertFitted(pane, session, 2);
                Assert.True(pane.View.TryGet(2, out _));
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(first.Scale, pane.Page.Zoom());
                Assert.Equal(first.Center.X, pane.Page.Center().X, 3);
                Assert.Equal(first.Center.Y, pane.Page.Center().Y, 3);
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
    public void Split_panes_keep_independent_page_views_for_the_same_session()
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
                var left = LaidOutPane();
                var right = LaidOutPane();
                left.Show(session, 1, record: false);
                ViewerTestHost.Await(left.Ready);
                right.Show(session, 1, record: false);
                ViewerTestHost.Await(right.Ready);
                Assert.True(right.View.TryGet(1, out var rightFirst));
                left.Page.ZoomIn();
                left.Page.SetHand(true);
                left.Page.Press(new Point(8, 6), 1);
                left.Page.Move(new Point(28, 26));
                left.Page.Release(new Point(28, 26));
                Assert.True(left.View.TryGet(1, out var written));
                Assert.NotEqual(written, rightFirst);
                right.Show(session, 2, record: false);
                ViewerTestHost.Await(right.Ready);
                right.Show(session, 1, record: false);
                ViewerTestHost.Await(right.Ready);
                Assert.Equal(rightFirst.Scale, right.Page.Zoom());
                Assert.Equal(rightFirst.Center.X, right.Page.Center().X, 3);
                Assert.Equal(rightFirst.Center.Y, right.Page.Center().Y, 3);
                Assert.Equal(written.Scale, left.Page.Zoom());
                Assert.Equal(written.Center.X, left.Page.Center().X, 3);
                Assert.Equal(written.Center.Y, left.Page.Center().Y, 3);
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
    public void Pan_or_zoom_leaves_the_other_pane_unchanged_when_both_show_the_same_page()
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
                var left = LaidOutPane();
                var right = LaidOutPane();
                left.Show(session, 1, record: false);
                ViewerTestHost.Await(left.Ready);
                right.Show(session, 1, record: false);
                ViewerTestHost.Await(right.Ready);
                var otherZoom = right.Page.Zoom();
                var otherCenter = right.Page.Center();
                left.Page.ZoomIn();
                left.Page.SetHand(true);
                left.Page.Press(new Point(8, 6), 1);
                left.Page.Move(new Point(28, 26));
                left.Page.Release(new Point(28, 26));
                Assert.True(left.View.TryGet(1, out var written));
                Assert.Equal(written.Scale, left.Page.Zoom());
                Assert.Equal(written.Center.X, left.Page.Center().X, 3);
                Assert.Equal(written.Center.Y, left.Page.Center().Y, 3);
                Assert.Equal(otherZoom, right.Page.Zoom());
                Assert.Equal(otherCenter.X, right.Page.Center().X, 3);
                Assert.Equal(otherCenter.Y, right.Page.Center().Y, 3);
                Assert.True(right.View.TryGet(1, out var otherSaved));
                Assert.Equal(otherZoom, otherSaved.Scale);
                Assert.Equal(otherCenter.X, otherSaved.Center.X, 3);
                Assert.Equal(otherCenter.Y, otherSaved.Center.Y, 3);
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
    public void History_restore_applies_only_to_the_restoring_pane_and_does_not_write_the_store()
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
                var left = LaidOutPane();
                var right = LaidOutPane();
                left.Show(session, 1, record: true);
                ViewerTestHost.Await(left.Ready);
                var historical = left.Read();
                right.Show(session, 1, record: true);
                ViewerTestHost.Await(right.Ready);
                var otherZoom = right.Page.Zoom();
                var otherCenter = right.Page.Center();
                left.Page.ZoomIn();
                Assert.True(left.View.TryGet(1, out var saved));
                Assert.True(left.History.TryPrevious(out var state));
                Assert.Equal(historical, state);
                left.Restore(session, state);
                ViewerTestHost.Await(left.Ready);
                Assert.Equal(historical.Zoom, left.Page.Zoom());
                Assert.Equal(historical.Center.X, left.Page.Center().X, 3);
                Assert.Equal(historical.Center.Y, left.Page.Center().Y, 3);
                Assert.Equal(otherZoom, right.Page.Zoom());
                Assert.Equal(otherCenter.X, right.Page.Center().X, 3);
                Assert.Equal(otherCenter.Y, right.Page.Center().Y, 3);
                Assert.True(left.View.TryGet(1, out var after));
                Assert.Equal(saved, after);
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
    public void History_restore_preserves_the_saved_view_the_same_pane_later_shows()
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
                var left = LaidOutPane();
                var right = LaidOutPane();
                left.Show(session, 1, record: true);
                ViewerTestHost.Await(left.Ready);
                var historical = left.Read();
                left.Page.ZoomIn();
                Assert.True(left.View.TryGet(1, out var saved));
                right.Show(session, 2, record: true);
                ViewerTestHost.Await(right.Ready);
                Assert.True(left.History.TryPrevious(out var state));
                Assert.Equal(historical, state);
                left.Restore(session, state);
                ViewerTestHost.Await(left.Ready);
                Assert.Equal(historical.Zoom, left.Page.Zoom());
                Assert.Equal(historical.Center.X, left.Page.Center().X, 3);
                Assert.Equal(historical.Center.Y, left.Page.Center().Y, 3);
                Assert.True(left.View.TryGet(1, out var after));
                Assert.Equal(saved, after);
                left.Show(session, 2, record: false);
                ViewerTestHost.Await(left.Ready);
                left.Show(session, 1, record: false);
                ViewerTestHost.Await(left.Ready);
                Assert.Equal(saved.Scale, left.Page.Zoom());
                Assert.Equal(saved.Center.X, left.Page.Center().X, 3);
                Assert.Equal(saved.Center.Y, left.Page.Center().Y, 3);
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
    public void Pan_or_zoom_leaves_panes_showing_a_different_page_unchanged()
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
                var left = LaidOutPane();
                var right = LaidOutPane();
                left.Show(session, 1, record: false);
                ViewerTestHost.Await(left.Ready);
                right.Show(session, 2, record: false);
                ViewerTestHost.Await(right.Ready);
                var otherZoom = right.Page.Zoom();
                var otherCenter = right.Page.Center();
                left.Page.ZoomIn();
                left.Page.SetHand(true);
                left.Page.Press(new Point(8, 6), 1);
                left.Page.Move(new Point(28, 26));
                left.Page.Release(new Point(28, 26));
                Assert.True(left.View.TryGet(1, out var written));
                Assert.Equal(written.Scale, left.Page.Zoom());
                Assert.Equal(otherZoom, right.Page.Zoom());
                Assert.Equal(otherCenter.X, right.Page.Center().X, 3);
                Assert.Equal(otherCenter.Y, right.Page.Center().Y, 3);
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
    public void Open_without_a_split_raises_session_and_focus_after_the_pane_is_ready()
    {
        var settings = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(first);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(second);
            ViewerTestHost.Run(() =>
            {
                using var documents = new DocumentSessions();
                var firstSession = new DocumentSession();
                var secondSession = new DocumentSession();
                ViewerTestHost.Open(firstSession, first);
                ViewerTestHost.Open(secondSession, second);
                documents.Add(firstSession);
                var page = new SurfacePageView();
                var root = new Grid();
                root.Children.Add(page);
                var grid = new Grid();
                grid.Children.Add(root);
                grid.Measure(new Size(400, 500));
                grid.Arrange(new Rect(0, 0, 400, 500));
                using var layout = new DocumentPaneLayout(
                    grid,
                    root,
                    page,
                    new UIPersistence(settings),
                    documents,
                    0.5,
                    4,
                    Brushes.Black,
                    _ => { });
                var sessionChanges = 0;
                var focusChanges = 0;
                var pageWhenSession = 0;
                DocumentSession? sessionWhenFocus = null;
                DocumentSession? expected = firstSession;
                layout.SessionChanged += (_, _) =>
                {
                    sessionChanges++;
                    pageWhenSession = layout.FocusNumber;
                    Assert.Same(expected, layout.FocusSession);
                    Assert.True(layout.FocusNumber >= 1);
                    Assert.True(firstSession.PageCount > 0);
                    Assert.NotNull(firstSession.Path);
                };
                layout.FocusChanged += (_, _) =>
                {
                    focusChanges++;
                    sessionWhenFocus = layout.FocusSession;
                    Assert.Same(expected, layout.FocusSession);
                    Assert.True(layout.FocusNumber >= 1);
                };
                ViewerTestHost.Await(layout.OpenDocumentAsync(firstSession));
                Assert.Equal(1, sessionChanges);
                Assert.Equal(1, focusChanges);
                Assert.Equal(1, pageWhenSession);
                Assert.Same(firstSession, sessionWhenFocus);
                Assert.Same(firstSession, layout.FocusSession);
                Assert.Equal(1, layout.FocusNumber);
                documents.Add(secondSession);
                expected = secondSession;
                sessionChanges = 0;
                focusChanges = 0;
                pageWhenSession = 0;
                sessionWhenFocus = null;
                ViewerTestHost.Await(layout.OpenDocumentAsync(secondSession));
                Assert.Equal(1, sessionChanges);
                Assert.Equal(1, focusChanges);
                Assert.Equal(1, pageWhenSession);
                Assert.Same(secondSession, sessionWhenFocus);
                Assert.Same(secondSession, layout.FocusSession);
                Assert.Equal(1, layout.FocusNumber);
                Assert.Equal(2, firstSession.PageCount);
                Assert.NotNull(firstSession.Path);
            });
        }
        finally
        {
            if (File.Exists(settings))
            {
                File.Delete(settings);
            }

            if (File.Exists(first))
            {
                File.Delete(first);
            }

            if (File.Exists(second))
            {
                File.Delete(second);
            }
        }
    }

    [Fact]
    public void Overlapping_renders_do_not_complete_each_others_signals()
    {
        ViewerTestHost.RunSta(() =>
        {
            var pane = LaidOutPane();
            var begin = typeof(DocumentPane).GetMethod("BeginRender", BindingFlags.Instance | BindingFlags.NonPublic);
            var end = typeof(DocumentPane).GetMethod("EndRender", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(begin);
            Assert.NotNull(end);
            var first = ((CancellationToken Token, TaskCompletionSource Signal))begin.Invoke(pane, null)!;
            var second = ((CancellationToken Token, TaskCompletionSource Signal))begin.Invoke(pane, null)!;
            Assert.True(first.Token.IsCancellationRequested);
            Assert.False(second.Token.IsCancellationRequested);
            Assert.False(first.Signal.Task.IsCompleted);
            Assert.False(second.Signal.Task.IsCompleted);
            end.Invoke(pane, [first.Signal]);
            Assert.True(first.Signal.Task.IsCompleted);
            Assert.False(second.Signal.Task.IsCompleted);
            end.Invoke(pane, [second.Signal]);
            Assert.True(second.Signal.Task.IsCompleted);
        });
    }

    [Fact]
    public void Overlapping_shows_keep_the_later_page_and_its_hold()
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
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(2, pane.Number);
                Assert.True(session.Pages[2].IsRendered);
                var changes = 0;
                var fittedWhenRaised = false;
                pane.PageChanged += (_, _) =>
                {
                    changes++;
                    fittedWhenRaised = Math.Abs(pane.Page.RenderSize.Width - (session.PageSize(2).Width * pane.Page.Zoom())) < 0.001;
                };
                pane.FitWidth(session);
                var width = session.PageSize(2).Width;
                Assert.Equal(pane.Page.RenderSize.Width, width * pane.Page.Zoom(), 3);
                Assert.Equal(1, changes);
                Assert.True(fittedWhenRaised);
                var given = Position.SinglePage(2, 1.25, pane.View.Center, pane.View.Position.HorizontalOffset);
                pane.SetPosition(given);
                Assert.Equal(given, pane.View.Position);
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
        return new DocumentPane(root, page, new DocumentViewPersistence(store, DocumentViewPersistence.Primary));
    }

    private static void AssertFitted(DocumentPane pane, DocumentSession session, int page)
    {
        var size = session.PageSize(page);
        var zoom = pane.Page.Zoom();
        var fittedWidth = zoom * size.Width;
        var fittedHeight = zoom * size.Height;
        Assert.True(fittedWidth <= pane.Page.RenderSize.Width + 1);
        Assert.True(fittedHeight <= pane.Page.RenderSize.Height + 1);
        Assert.True(Math.Abs(fittedWidth - pane.Page.RenderSize.Width) < 1.5
            || Math.Abs(fittedHeight - pane.Page.RenderSize.Height) < 1.5);
        var camera = pane.Page.Camera();
        Assert.Equal((pane.Page.RenderSize.Width - fittedWidth) / 2, camera.PanX, 3);
        Assert.Equal((pane.Page.RenderSize.Height - fittedHeight) / 2, camera.PanY, 3);
    }
}
