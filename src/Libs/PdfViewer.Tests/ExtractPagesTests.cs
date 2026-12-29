using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfLibrary.Structure;
using PdfViewer;
using PdfViewer.Surface;
using PDFiumCore;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ExtractPagesTests
{
    [Theory]
    [InlineData("1-5, 8, 12-15", 15, new[] { 1, 2, 3, 4, 5, 8, 12, 13, 14, 15 })]
    [InlineData("2", 3, new[] { 2 })]
    [InlineData("3-3", 3, new[] { 3 })]
    [InlineData("1,1,2", 3, new[] { 1, 2 })]
    public void Range_parser_accepts_valid_page_lists(string text, int pageCount, int[] expected)
    {
        Assert.True(ExtractPagesDialog.TryParse(text, pageCount, out var pages));
        Assert.Equal(expected, pages);
    }

    [Theory]
    [InlineData("", 5)]
    [InlineData(" ", 5)]
    [InlineData("0", 5)]
    [InlineData("6", 5)]
    [InlineData("5-1", 5)]
    [InlineData("1-", 5)]
    [InlineData("-2", 5)]
    [InlineData("a", 5)]
    [InlineData("1,,2", 5)]
    [InlineData("1-2-3", 5)]
    public void Range_parser_rejects_invalid_page_lists(string text, int pageCount)
    {
        Assert.False(ExtractPagesDialog.TryParse(text, pageCount, out var pages));
        Assert.Empty(pages);
    }

    [Fact]
    public void Range_box_is_shown_and_enabled_only_when_page_range_is_checked()
    {
        ViewerTestHost.RunSta(() =>
        {
            var dialog = new ExtractPagesDialog(5, 2, [2, 4], ExtractPagesChoice.CurrentPage);
            try
            {
                dialog.Show();
                Assert.False(dialog.RangeText.IsEnabled);
                Assert.Equal(Visibility.Collapsed, dialog.RangeText.Visibility);
                dialog.SelectedChoice.IsChecked = true;
                Assert.False(dialog.RangeText.IsEnabled);
                Assert.Equal(Visibility.Collapsed, dialog.RangeText.Visibility);
                dialog.RangeChoice.IsChecked = true;
                Assert.True(dialog.RangeText.IsEnabled);
                Assert.Equal(Visibility.Visible, dialog.RangeText.Visibility);
                dialog.CurrentChoice.IsChecked = true;
                Assert.False(dialog.RangeText.IsEnabled);
                Assert.Equal(Visibility.Collapsed, dialog.RangeText.Visibility);
            }
            finally
            {
                dialog.Close();
            }
        });
    }

    [Fact]
    public void Ok_stays_disabled_until_the_choice_resolves_and_a_name_is_present()
    {
        ViewerTestHost.RunSta(() =>
        {
            var dialog = new ExtractPagesDialog(5, 2, [2, 4], ExtractPagesChoice.CurrentPage);
            try
            {
                dialog.Show();
                Assert.False(dialog.OkButton.IsEnabled);
                dialog.NameText.Text = "Out";
                Assert.True(dialog.OkButton.IsEnabled);
                dialog.RangeChoice.IsChecked = true;
                Assert.False(dialog.OkButton.IsEnabled);
                dialog.RangeText.Text = "9";
                Assert.False(dialog.OkButton.IsEnabled);
                dialog.RangeText.Text = "1-2, 5";
                Assert.True(dialog.OkButton.IsEnabled);
                dialog.NameText.Text = "  ";
                Assert.False(dialog.OkButton.IsEnabled);
                dialog.SelectedChoice.IsChecked = true;
                dialog.NameText.Text = "Out";
                Assert.True(dialog.OkButton.IsEnabled);
            }
            finally
            {
                dialog.Close();
            }
        });
    }

    [Fact]
    public void Menu_launch_defaults_to_the_current_page()
    {
        WithHost(3, (window, session, storePath) =>
        {
            ShowPage(window, 2);
            OpenDialogFromMenu(window, dialog =>
            {
                Assert.True(dialog.CurrentChoice.IsChecked);
                Assert.False(dialog.SelectedChoice.IsChecked);
                Assert.True(dialog.TryPages(out var pages));
                Assert.Equal([2], pages);
            });
        });
    }

    [Fact]
    public void Thumbnail_right_click_prefills_the_clicked_page()
    {
        WithHost(3, (window, session, storePath) =>
        {
            OpenDialogFromThumbnail(window, 1, dialog =>
            {
                Assert.True(dialog.SelectedChoice.IsChecked);
                Assert.True(dialog.TryPages(out var pages));
                Assert.Equal([2], pages);
            });
        });
    }

    [Fact]
    public void Thumbnail_right_click_prefills_the_current_multi_selection()
    {
        WithHost(4, (window, session, storePath) =>
        {
            var list = window.CurrentPageList;
            list.SelectedItems.Clear();
            list.SelectedItems.Add(list.Items[0]);
            list.SelectedItems.Add(list.Items[2]);
            list.SelectedItems.Add(list.Items[3]);
            OpenDialogFromThumbnail(window, 2, dialog =>
            {
                Assert.True(dialog.SelectedChoice.IsChecked);
                Assert.True(dialog.TryPages(out var pages));
                Assert.Equal([1, 3, 4], pages);
            });
        });
    }

    [Fact]
    public void Extract_opens_a_named_tab_with_ordered_pages_and_leaves_the_original_open()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-extract-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            WritePrepared(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session?.PageCount == 3 && window.Session.Pages.ContainsKey(1), 10000);
                    var original = Assert.IsType<DocumentSession>(window.Session);
                    original.Page(2).Layer.Add(new HighlightMarkup([new Rect(36, 36, 48, 12)], Colors.Yellow, SurfaceHighlightDefaults.FallbackOpacity));
                    var originalPdf = original.RequirePdf().ToArray();
                    AcceptExtract(window, "Pages two-three", "2-3");
                    ViewerTestHost.Until(() => DocumentPaneTabs.HostStrip(window).Items.Count == 2 && window.Session is DocumentSession opened && opened.Title == "Pages two-three", 10000);

                    var extracted = Assert.IsType<DocumentSession>(window.Session);
                    Assert.NotSame(original, extracted);
                    Assert.Equal("Pages two-three", extracted.Title);
                    Assert.Equal(2, extracted.PageCount);
                    Assert.Equal(3, original.PageCount);
                    Assert.Equal(originalPdf, original.RequirePdf());
                    Assert.True(original.Pages.ContainsKey(1) || original.PageCount == 3);

                    using var document = PdfDocument.Load(new MemoryStream(extracted.RequirePdf()), leaveOpen: false);
                    Assert.Equal(2, document.PageCount);
                    Assert.Contains("Two", document.GetPage(0)!.ExtractText());
                    Assert.Contains("Three", document.GetPage(1)!.ExtractText());
                    Assert.DoesNotContain("One", document.GetPage(0)!.ExtractText());
                    AssertSize(extracted.RequirePdf(), 0, 400, 500);
                    AssertSize(extracted.RequirePdf(), 1, 612, 792);
                    Assert.Equal(1, PageRotation(extracted.RequirePdf(), 0));
                    Assert.Equal(0, PageRotation(extracted.RequirePdf(), 1));
                    Assert.Contains(SurfaceMarkupFile.Read(extracted.RequirePdf()), item => item.Page == 1 && item.Markup is HighlightMarkup);

                    var strip = DocumentPaneTabs.HostStrip(window);
                    DocumentPaneTabs.SelectTab(strip, 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, original));
                    Assert.Equal(3, original.PageCount);
                    Assert.Equal(originalPdf, original.RequirePdf());
                    using var kept = PdfDocument.Load(new MemoryStream(original.RequirePdf()), leaveOpen: false);
                    Assert.Contains("One", kept.GetPage(0)!.ExtractText());
                    Assert.Contains("Two", kept.GetPage(1)!.ExtractText());
                    Assert.Contains("Three", kept.GetPage(2)!.ExtractText());
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            Cleanup(path, storePath);
        }
    }

    [Fact]
    public void Saving_an_extracted_document_replaces_the_extract_name_with_the_file_name()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var saved = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-extract-save-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session?.PageCount == 2, 10000);
                    AcceptExtract(window, "Named extract", "1");
                    ViewerTestHost.Until(() => window.Session is DocumentSession opened && opened.Title == "Named extract", 10000);
                    var extracted = Assert.IsType<DocumentSession>(window.Session);
                    extracted.AssignPath(saved);
                    Assert.Equal(Path.GetFileName(saved), extracted.Title);
                    ViewerTestHost.Await(extracted.SaveAsync());
                    Assert.Equal(Path.GetFileName(saved), extracted.Title);
                    Assert.True(File.Exists(saved));
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            Cleanup(path, storePath);
            if (File.Exists(saved))
            {
                File.Delete(saved);
            }
        }
    }

    [Fact]
    public void Extract_keeps_and_renumbers_bookmarks_that_point_at_extracted_pages()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-extract-marks-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Four", 72, 520, "Helvetica", 12))
                .AddBookmark("One", 0)
                .AddBookmark("Three", 2)
                .AddBookmark("Four", 3)
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session?.PageCount == 4, 10000);
                    AcceptExtract(window, "Kept marks", "2-3");
                    ViewerTestHost.Until(() => window.Session is DocumentSession opened && opened.Title == "Kept marks", 10000);
                    var extracted = Assert.IsType<DocumentSession>(window.Session);
                    var bookmark = Assert.Single(extracted.Bookmarks);
                    Assert.Equal("Three", bookmark.Title);
                    Assert.Equal(2, bookmark.Page);
                    var loaded = PdfPageImport.Bookmarks(extracted.RequirePdf());
                    var written = Assert.Single(loaded);
                    Assert.Equal("Three", written.Title);
                    Assert.Equal(2, written.Page);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            Cleanup(path, storePath);
        }
    }

    [Fact]
    public void Extract_pages_is_disabled_when_no_document_is_open()
    {
        var storePath = Path.Combine(Path.GetTempPath(), "csi-extract-empty-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    var item = Assert.IsType<MenuItem>(window.FindName("ExtractPagesItem"));
                    Assert.False(item.IsEnabled);
                    item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Assert.Empty(window.OwnedWindows);
                    Assert.Null(window.Session);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    private static void WithHost(int pages, Action<SurfaceHostWindow, DocumentSession, string> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-extract-host-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= pages; page++)
            {
                var label = page.ToString();
                builder.AddPage(content => content.AddText(label, 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session?.PageCount == pages && window.CurrentPageList.Items.Count == pages, 10000);
                    window.UpdateLayout();
                    body(window, window.Session!, storePath);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            Cleanup(path, storePath);
        }
    }

    private static void ShowPage(SurfaceHostWindow window, int visual)
    {
        var list = window.CurrentPageList;
        list.SelectedIndex = visual - 1;
        ViewerTestHost.Until(() => list.SelectedIndex == visual - 1);
        window.UpdateLayout();
    }

    private static void OpenDialogFromMenu(SurfaceHostWindow window, Action<ExtractPagesDialog> inspect)
    {
        window.Dispatcher.BeginInvoke(() => InspectAndClose(window, inspect));
        Assert.IsType<MenuItem>(window.FindName("ExtractPagesItem")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }

    private static void OpenDialogFromThumbnail(SurfaceHostWindow window, int index, Action<ExtractPagesDialog> inspect)
    {
        window.Dispatcher.BeginInvoke(() => InspectAndClose(window, inspect));
        var list = window.CurrentPageList;
        window.UpdateLayout();
        var item = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(index));
        var center = item.TranslatePoint(new Point(item.ActualWidth / 2, item.ActualHeight / 2), list);
        Assert.IsType<PagesPanel>(window.Pages).RightDown(center);
        var extract = Menu(Assert.IsType<ContextMenu>(list.ContextMenu), PagesPanel.ExtractPagesHeader);
        extract.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }

    private static void InspectAndClose(SurfaceHostWindow owner, Action<ExtractPagesDialog> inspect)
    {
        var dialog = WaitDialog(owner);
        try
        {
            inspect(dialog);
        }
        finally
        {
            dialog.Close();
        }
    }

    private static void AcceptExtract(SurfaceHostWindow window, string name, string range)
    {
        window.Dispatcher.BeginInvoke(() =>
        {
            var dialog = WaitDialog(window);
            dialog.RangeChoice.IsChecked = true;
            dialog.RangeText.Text = range;
            dialog.NameText.Text = name;
            Assert.True(dialog.OkButton.IsEnabled);
            dialog.OkButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });
        Assert.IsType<MenuItem>(window.FindName("ExtractPagesItem")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }

    private static ExtractPagesDialog WaitDialog(SurfaceHostWindow owner)
    {
        ExtractPagesDialog? dialog = null;
        ViewerTestHost.Until(() => (dialog = FindDialog(owner)) is not null, 10000);
        return dialog!;
    }

    private static ExtractPagesDialog? FindDialog(SurfaceHostWindow owner)
    {
        foreach (Window window in owner.OwnedWindows)
        {
            if (window is ExtractPagesDialog dialog)
            {
                return dialog;
            }
        }

        return null;
    }

    private static MenuItem Menu(ContextMenu menu, string header)
    {
        foreach (var item in menu.Items.OfType<MenuItem>())
        {
            if (Equals(item.Header, header))
            {
                return item;
            }
        }

        throw new InvalidOperationException("The menu has no " + header + " item.");
    }

    private static void WritePrepared(string path)
    {
        var raw = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .Save(raw);
            File.WriteAllBytes(path, Prepare(File.ReadAllBytes(raw)));
        }
        finally
        {
            if (File.Exists(raw))
            {
                File.Delete(raw);
            }
        }
    }

    private static byte[] Prepare(byte[] pdf)
    {
        PdfLibrary.EnsureInitialized();
        using var document = PdfMemDocument.Open(pdf);
        var page = fpdfview.FPDF_LoadPage(document.Handle, 1) ?? throw new InvalidOperationException("The prepared page could not be opened.");
        try
        {
            fpdf_edit.FPDFPageSetRotation(page, 1);
            fpdf_transformpage.FPDFPageSetMediaBox(page, 0, 0, 400, 500);
            fpdf_transformpage.FPDFPageSetCropBox(page, 0, 0, 400, 500);
        }
        finally
        {
            fpdfview.FPDF_ClosePage(page);
        }

        return PdfFileWriter.SaveCopy(document.Handle, "PDFium could not save the prepared page.");
    }

    private static void AssertSize(byte[] pdf, int index, float width, float height)
    {
        using var document = PdfDocument.Load(new MemoryStream(pdf), leaveOpen: false);
        var media = document.GetPage(index)!.GetMediaBox();
        Assert.Equal(width, media.Width, 1);
        Assert.Equal(height, media.Height, 1);
    }

    private static int PageRotation(byte[] pdf, int index)
    {
        PdfLibrary.EnsureInitialized();
        using var document = PdfMemDocument.Open(pdf);
        var page = fpdfview.FPDF_LoadPage(document.Handle, index) ?? throw new InvalidOperationException("The extracted page could not be opened.");
        try
        {
            return fpdf_edit.FPDFPageGetRotation(page);
        }
        finally
        {
            fpdfview.FPDF_ClosePage(page);
        }
    }

    private static void Cleanup(string path, string storePath)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        var directory = Path.GetDirectoryName(storePath);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }
}
