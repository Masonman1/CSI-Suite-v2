using System.IO;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PdfBookmarkTests
{
    private static string SamplePath => Path.Combine(AppContext.BaseDirectory, "sample.pdf");

    [Fact]
    public void Load_reads_outline_titles_pages_and_children()
    {
        UsePdf(BuildOutlinePdf(), control =>
        {
            Assert.Equal(4, control.Bookmarks.Count);
            Assert.Equal(Visibility.Visible, control.Outline.Visibility);

            var chapter = control.Bookmarks[0];
            Assert.Equal("Chapter", chapter.Title);
            Assert.Equal(1, chapter.Page);
            var section = Assert.Single(chapter.Children);
            Assert.Equal("Section", section.Title);
            Assert.Equal(2, section.Page);
            Assert.Empty(section.Children);

            Assert.Equal("End", control.Bookmarks[1].Title);
            Assert.Equal(2, control.Bookmarks[1].Page);
            Assert.Empty(control.Bookmarks[1].Children);

            Assert.Equal("Link", control.Bookmarks[2].Title);
            Assert.Null(control.Bookmarks[2].Page);

            Assert.Equal("Café", control.Bookmarks[3].Title);
            Assert.Equal(1, control.Bookmarks[3].Page);
        });
    }

    [Fact]
    public void Load_without_an_outline_exposes_an_empty_list()
    {
        RunSta(() =>
        {
            using var control = new PdfViewerControl();
            Assert.Empty(control.Bookmarks);
            Assert.Equal(Visibility.Collapsed, control.Outline.Visibility);

            control.Load(SamplePath);
            Assert.Empty(control.Bookmarks);
            Assert.Equal(Visibility.Collapsed, control.Outline.Visibility);
        });
    }

    [Fact]
    public void Pane_tab_uses_the_bookmark_title()
    {
        UseShown(BuildOutlinePdf(), control =>
        {
            ViewerTestHost.Until(() => control.PageImage.Source is not null);
            Assert.Equal("Chapter", control.PrimaryTab.Content);
        });
    }

    [Fact]
    public void Selecting_a_bookmark_opens_its_page_without_changing_zoom()
    {
        UseShown(BuildOutlinePdf(), control =>
        {
            control.Zoom = 2;
            Select(control, control.Bookmarks[0].Children[0]);
            Assert.Equal(2, control.CurrentPage);
            Assert.Equal(2d, control.Zoom);

            Select(control, control.Bookmarks[2]);
            Assert.Equal(2, control.CurrentPage);
            Assert.Equal(2d, control.Zoom);
        });
    }

    [Fact]
    public void Page_change_selects_the_bookmark_and_replaces_the_drawing()
    {
        UseShown(BuildOutlinePdf(), control =>
        {
            ViewerTestHost.Until(() => control.PageImage.Source is not null);
            var chapter = Assert.IsType<PdfBookmark>(control.Outline.SelectedItem);
            Assert.Equal("Chapter", chapter.Title);
            var first = control.PageImage.Source;
            control.CurrentPage = 2;
            Assert.Equal(2, control.CurrentPage);
            var section = Assert.IsType<PdfBookmark>(control.Outline.SelectedItem);
            Assert.Equal("Section", section.Title);
            Assert.NotSame(first, control.PageImage.Source);
            Assert.IsType<DrawingGroup>(Assert.IsType<DrawingImage>(control.PageImage.Source).Drawing);
        });
    }

    [Fact]
    public void Dispose_clears_bookmarks()
    {
        UsePdf(BuildOutlinePdf(), control =>
        {
            Assert.NotEmpty(control.Bookmarks);
            control.Dispose();
            Assert.Empty(control.Bookmarks);
            Assert.Equal(Visibility.Collapsed, control.Outline.Visibility);
        });
    }

    [Fact]
    public void Rename_updates_the_tree_and_the_saved_document()
    {
        byte[]? saved = null;
        UseShown(BuildOutlinePdf(), (control, path) =>
        {
            var before = File.ReadAllBytes(path);
            control.CurrentPage = 2;
            control.Zoom = 2;
            control.RenameBookmark(control.Bookmarks[0], "Café Intro");
            Assert.Equal("Café Intro", control.Bookmarks[0].Title);
            Assert.Equal(1, control.Bookmarks[0].Page);
            Assert.Equal("Section", Assert.Single(control.Bookmarks[0].Children).Title);
            Assert.Equal(2, control.CurrentPage);
            Assert.Equal(2d, control.Zoom);
            saved = control.Save();
            Assert.Equal(before, File.ReadAllBytes(path));
            Select(control, control.Bookmarks[0]);
            Assert.Equal(1, control.CurrentPage);
            Assert.Equal(2d, control.Zoom);
        });

        UsePdf(saved!, copy =>
        {
            Assert.Equal("Café Intro", copy.Bookmarks[0].Title);
            Assert.Equal(1, copy.Bookmarks[0].Page);
            Assert.Equal("Section", Assert.Single(copy.Bookmarks[0].Children).Title);
            Assert.Equal(2, copy.Bookmarks[0].Children[0].Page);
            Assert.Equal("Café", copy.Bookmarks[3].Title);
            Assert.Equal(1, copy.Bookmarks[3].Page);
            Assert.Null(copy.Bookmarks[2].Page);
            Assert.Equal(2, copy.PageCount);
        });
    }

    [Fact]
    public void Reparent_moves_a_bookmark_and_save_reloads_the_tree()
    {
        byte[]? saved = null;
        UsePdf(BuildOutlinePdf(), control =>
        {
            control.Zoom = 1.5;
            var page = control.CurrentPage;
            Assert.Throws<InvalidOperationException>(() =>
                control.ReparentBookmark(control.Bookmarks[0], control.Bookmarks[0].Children[0]));
            control.ReparentBookmark(control.Bookmarks[0].Children[0], control.Bookmarks[1]);
            Assert.Empty(control.Bookmarks[0].Children);
            var moved = Assert.Single(control.Bookmarks[1].Children);
            Assert.Equal("Section", moved.Title);
            Assert.Equal(2, moved.Page);
            Assert.Equal("End", control.Bookmarks[1].Title);
            Assert.Equal(page, control.CurrentPage);
            Assert.Equal(1.5, control.Zoom);
            Assert.Throws<InvalidOperationException>(() =>
                control.ReparentBookmark(control.Bookmarks[1], control.Bookmarks[1].Children[0]));
            saved = control.Save();
        });

        UsePdf(saved!, copy =>
        {
            Assert.Empty(copy.Bookmarks[0].Children);
            Assert.Equal("Section", Assert.Single(copy.Bookmarks[1].Children).Title);
            Assert.Equal(2, copy.Bookmarks[1].Children[0].Page);
            Assert.Equal(2, copy.PageCount);
        });
    }

    [Fact]
    public void Add_appends_a_root_bookmark_and_save_reloads_it()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        File.Copy(SamplePath, path);
        byte[]? saved = null;
        try
        {
            RunSta(() =>
            {
                using var control = new PdfViewerControl();
                control.Load(path);
                var before = File.ReadAllBytes(path);
                control.CurrentPage = 2;
                control.Zoom = 2;
                control.AddBookmark(null, "Bookmark", 2);
                var added = Assert.Single(control.Bookmarks);
                Assert.Equal("Bookmark", added.Title);
                Assert.Equal(2, added.Page);
                Assert.Empty(added.Children);
                Assert.Equal(Visibility.Visible, control.Outline.Visibility);
                Assert.Equal(2, control.CurrentPage);
                Assert.Equal(2d, control.Zoom);
                saved = control.Save();
                Assert.Equal(before, File.ReadAllBytes(path));
            });
        }
        finally
        {
            File.Delete(path);
        }

        UsePdf(saved!, copy =>
        {
            var added = Assert.Single(copy.Bookmarks);
            Assert.Equal("Bookmark", added.Title);
            Assert.Equal(2, added.Page);
            Assert.Equal(2, copy.PageCount);
        });
    }

    [Fact]
    public void Delete_removes_a_bookmark_and_save_reloads_the_tree()
    {
        byte[]? withoutSection = null;
        byte[]? empty = null;
        UsePdf(BuildOutlinePdf(), control =>
        {
            control.Zoom = 2;
            var page = control.CurrentPage;
            control.DeleteBookmark(control.Bookmarks[0].Children[0]);
            Assert.Empty(control.Bookmarks[0].Children);
            Assert.Equal("Chapter", control.Bookmarks[0].Title);
            Assert.Equal(4, control.Bookmarks.Count);
            Assert.Equal(page, control.CurrentPage);
            Assert.Equal(2d, control.Zoom);
            withoutSection = control.Save();

            while (control.Bookmarks.Count > 0)
            {
                control.DeleteBookmark(control.Bookmarks[0]);
            }

            Assert.Empty(control.Bookmarks);
            Assert.Equal(Visibility.Collapsed, control.Outline.Visibility);
            Assert.Equal(page, control.CurrentPage);
            Assert.Equal(2d, control.Zoom);
            empty = control.Save();
        });

        UsePdf(withoutSection!, copy =>
        {
            Assert.Equal("Chapter", copy.Bookmarks[0].Title);
            Assert.Empty(copy.Bookmarks[0].Children);
            Assert.Equal(4, copy.Bookmarks.Count);
        });
        UsePdf(empty!, copy =>
        {
            Assert.Empty(copy.Bookmarks);
            Assert.Equal(Visibility.Collapsed, copy.Outline.Visibility);
            Assert.Equal(2, copy.PageCount);
        });
    }

    private static void Select(PdfViewerControl control, PdfBookmark bookmark)
    {
        control.UpdateLayout();
        var item = Find(control.Outline, bookmark)
            ?? throw new InvalidOperationException("Bookmark is not in the tree.");
        item.IsSelected = true;
        Pump();
    }

    private static TreeViewItem? Find(ItemsControl parent, PdfBookmark bookmark)
    {
        parent.UpdateLayout();
        foreach (var entry in parent.Items)
        {
            if (parent.ItemContainerGenerator.ContainerFromItem(entry) is not TreeViewItem node)
            {
                continue;
            }

            if (ReferenceEquals(entry, bookmark))
            {
                return node;
            }

            node.IsExpanded = true;
            node.UpdateLayout();
            var nested = Find(node, bookmark);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private static byte[] BuildOutlinePdf()
    {
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R /Outlines 5 0 R >>",
            "<< /Type /Pages /Count 2 /Kids [3 0 R 4 0 R] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72] >>",
            "<< /Type /Outlines /First 6 0 R /Last 9 0 R /Count 5 >>",
            "<< /Title (Chapter) /Parent 5 0 R /Next 7 0 R /Dest [3 0 R /Fit] /First 10 0 R /Last 10 0 R /Count 1 >>",
            "<< /Title (End) /Parent 5 0 R /Prev 6 0 R /Next 8 0 R /A << /S /GoTo /D [4 0 R /Fit] >> >>",
            "<< /Title (Link) /Parent 5 0 R /Prev 7 0 R /Next 9 0 R /A << /S /URI /URI (https://example.test) >> >>",
            "<< /Title <FEFF00430061006600E9> /Parent 5 0 R /Prev 8 0 R /Dest [3 0 R /Fit] >>",
            "<< /Title (Section) /Parent 6 0 R /Dest [4 0 R /Fit] >>"
        };

        var builder = new StringBuilder();
        builder.Append("%PDF-1.4\n");
        var offsets = new int[objects.Length];
        for (var i = 0; i < objects.Length; i++)
        {
            offsets[i] = Encoding.ASCII.GetByteCount(builder.ToString());
            builder.Append(i + 1);
            builder.Append(" 0 obj\n");
            builder.Append(objects[i]);
            builder.Append("\nendobj\n");
        }

        var xref = Encoding.ASCII.GetByteCount(builder.ToString());
        builder.Append("xref\n0 ");
        builder.Append(objects.Length + 1);
        builder.Append("\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            builder.Append(offset.ToString("D10"));
            builder.Append(" 00000 n \n");
        }

        builder.Append("trailer\n<< /Size ");
        builder.Append(objects.Length + 1);
        builder.Append(" /Root 1 0 R >>\nstartxref\n");
        builder.Append(xref);
        builder.Append("\n%%EOF\n");
        return Encoding.ASCII.GetBytes(builder.ToString());
    }

    private static void UsePdf(byte[] pdf, Action<PdfViewerControl> action)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(path, pdf);
        try
        {
            RunSta(() =>
            {
                using var control = new PdfViewerControl();
                control.Load(path);
                action(control);
            });
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void UseShown(byte[] pdf, Action<PdfViewerControl> action)
    {
        UseShown(pdf, (control, _) => action(control));
    }

    private static void UseShown(byte[] pdf, Action<PdfViewerControl, string> action)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(path, pdf);
        try
        {
            RunSta(() =>
            {
                var control = new PdfViewerControl();
                Window? window = null;
                try
                {
                    control.Load(path);
                    window = new Window
                    {
                        WindowStartupLocation = WindowStartupLocation.Manual,
                        Left = 40,
                        Top = 40,
                        Width = 480,
                        Height = 360,
                        ShowInTaskbar = false,
                        Topmost = true,
                        Content = control
                    };
                    window.Show();
                    control.UpdateLayout();
                    action(control, path);
                }
                finally
                {
                    window?.Close();
                    control.Dispose();
                }
            });
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
    }

    private static void RunSta(Action action)
    {
        Common.UI.Tests.ThemeManagerTests.EnsurePack();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
