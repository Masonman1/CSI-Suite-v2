using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using PdfLibrary.Builder;
using PdfLibrary.Structure;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class SplitDocumentTests
{
    [Fact]
    public void Split_names_files_from_label_then_bookmark_then_page_number()
    {
        WithHost(WriteNamedSource, (window, session, path) =>
        {
            AcceptSplit(window);
            var folder = SplitFolder(path);
            Assert.True(File.Exists(Path.Combine(folder, "Cover.pdf")));
            Assert.True(File.Exists(Path.Combine(folder, "Chapter.pdf")));
            Assert.True(File.Exists(Path.Combine(folder, "Page 3.pdf")));
            Assert.False(File.Exists(Path.Combine(folder, "Intro.pdf")));
            Assert.Equal(1, PageCount(Path.Combine(folder, "Cover.pdf")));
            Assert.Equal(1, PageCount(Path.Combine(folder, "Chapter.pdf")));
            Assert.Equal(1, PageCount(Path.Combine(folder, "Page 3.pdf")));
            Assert.Contains("One", PageText(Path.Combine(folder, "Cover.pdf")));
            Assert.Contains("Two", PageText(Path.Combine(folder, "Chapter.pdf")));
            Assert.Contains("Three", PageText(Path.Combine(folder, "Page 3.pdf")));
            Assert.Equal(3, session.PageCount);
        });
    }

    [Fact]
    public void Split_writes_one_file_per_page_and_opens_no_tab()
    {
        WithHost(WritePlainSource, (window, session, path) =>
        {
            var tabs = DocumentPaneTabs.HostStrip(window).Items.Count;
            AcceptSplit(window);
            var files = Directory.GetFiles(SplitFolder(path), "*.pdf");
            Assert.Equal(session.PageCount, files.Length);
            Assert.Equal(3, files.Length);
            Assert.Equal(tabs, DocumentPaneTabs.HostStrip(window).Items.Count);
            Assert.Same(session, window.Session);
        });
    }

    [Fact]
    public void Split_completion_dialog_reports_the_file_count()
    {
        WithHost(WritePlainSource, (window, _, path) =>
        {
            Assert.Equal("3 files created", SplitDocumentLaunch.CountText(3));
            string? message = null;
            window.Dispatcher.BeginInvoke(() =>
            {
                message = WaitMessage();
                CloseMessage();
            });
            ClickMenu(window);
            ViewerTestHost.Until(() => message is not null, 10000);
            Assert.Equal("3 files created", message);
            Assert.Equal(3, Directory.GetFiles(SplitFolder(path), "*.pdf").Length);
        });
    }

    [Fact]
    public void Split_from_the_thumbnail_menu_writes_the_same_folder()
    {
        WithHost(WritePlainSource, (window, session, path) =>
        {
            AcceptSplitFromThumbnail(window);
            Assert.Equal(session.PageCount, Directory.GetFiles(SplitFolder(path), "*.pdf").Length);
            Assert.Single(DocumentPaneTabs.HostStrip(window).Items);
        });
    }

    [Fact]
    public void Split_is_disabled_when_the_document_has_no_path()
    {
        var folder = Path.Combine(Path.GetTempPath(), "csi-split-nopath-src-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "source.pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-split-nopath-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            WritePlainSource(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session?.PageCount == 3, 10000);
                    AcceptExtract(window);
                    ViewerTestHost.Until(() => window.Session is DocumentSession opened && opened.Title == "Extracted" && string.IsNullOrWhiteSpace(opened.Path), 10000);
                    var item = Assert.IsType<MenuItem>(window.FindName("SplitDocumentItem"));
                    Assert.False(item.IsEnabled);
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
            Cleanup(folder, storePath);
        }
    }

    private static void WithHost(Action<string> write, Action<SurfaceHostWindow, DocumentSession, string> body)
    {
        var folder = Path.Combine(Path.GetTempPath(), "csi-split-src-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "source.pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-split-host-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            write(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session?.PageCount == 3 && window.CurrentPageList.Items.Count == 3, 10000);
                    window.UpdateLayout();
                    Assert.True(Assert.IsType<MenuItem>(window.FindName("SplitDocumentItem")).IsEnabled);
                    body(window, window.Session!, path);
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
            Cleanup(folder, storePath);
        }
    }

    private static void AcceptSplit(SurfaceHostWindow window)
    {
        window.Dispatcher.BeginInvoke(CloseMessage);
        ClickMenu(window);
        ViewerTestHost.Until(() => Directory.Exists(SplitFolder(window.Session!.Path!)), 10000);
    }

    private static void AcceptSplitFromThumbnail(SurfaceHostWindow window)
    {
        window.Dispatcher.BeginInvoke(CloseMessage);
        var list = window.CurrentPageList;
        window.UpdateLayout();
        var item = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(0));
        var center = item.TranslatePoint(new Point(item.ActualWidth / 2, item.ActualHeight / 2), list);
        Assert.IsType<PagesPanel>(window.Pages).RightDown(center);
        Menu(Assert.IsType<ContextMenu>(list.ContextMenu), PagesPanel.SplitDocumentHeader)
            .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ViewerTestHost.Until(() => Directory.Exists(SplitFolder(window.Session!.Path!)), 10000);
    }

    private static void ClickMenu(SurfaceHostWindow window)
    {
        Assert.IsType<MenuItem>(window.FindName("SplitDocumentItem")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }

    private static void CloseMessage()
    {
        var box = WaitMessageHandle();
        SendMessage(box, 0x0010, IntPtr.Zero, IntPtr.Zero);
    }

    private static string WaitMessage()
    {
        var box = WaitMessageHandle();
        var found = string.Empty;
        EnumChildWindows(box, (child, _) =>
        {
            var text = new StringBuilder(256);
            GetWindowText(child, text, text.Capacity);
            if (text.ToString().Contains("files created", StringComparison.Ordinal))
            {
                found = text.ToString();
                return false;
            }

            return true;
        }, IntPtr.Zero);
        return found;
    }

    private static IntPtr WaitMessageHandle()
    {
        var box = IntPtr.Zero;
        ViewerTestHost.Until(() => (box = FindWindow("#32770", "Split document")) != IntPtr.Zero, 10000);
        return box;
    }

    private static void AcceptExtract(SurfaceHostWindow window)
    {
        window.Dispatcher.BeginInvoke(() =>
        {
            ExtractPagesDialog? dialog = null;
            ViewerTestHost.Until(() => (dialog = FindExtract(window)) is not null, 10000);
            dialog!.RangeChoice.IsChecked = true;
            dialog.RangeText.Text = "1";
            dialog.NameText.Text = "Extracted";
            dialog.OkButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });
        Assert.IsType<MenuItem>(window.FindName("ExtractPagesItem")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }

    private static ExtractPagesDialog? FindExtract(SurfaceHostWindow owner)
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

    private static void WritePlainSource(string path)
    {
        PdfDocumentBuilder.Create()
            .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
            .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
            .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
            .Save(path);
    }

    private static void WriteNamedSource(string path)
    {
        var raw = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .AddBookmark("Intro", 0)
                .AddBookmark("Chapter", 1)
                .Save(raw);
            File.WriteAllBytes(path, WithPageLabel(Normalize(File.ReadAllBytes(raw)), 0, "Cover"));
        }
        finally
        {
            if (File.Exists(raw))
            {
                File.Delete(raw);
            }
        }
    }

    private static byte[] Normalize(byte[] pdf)
    {
        PdfLibrary.EnsureInitialized();
        using var document = PdfMemDocument.Open(pdf);
        return PdfFileWriter.SaveVersion(document.Handle, 14, "PDFium could not save the labeled document.");
    }

    private static byte[] WithPageLabel(byte[] pdf, int pageIndex, string label)
    {
        var document = PdfCrossReference.Open(pdf);
        var catalog = document.Dict(document.Root);
        var text = new StringBuilder();
        text.Append("<<");
        foreach (var (name, value) in catalog.Items)
        {
            if (name == "PageLabels")
            {
                continue;
            }

            text.Append(' ');
            text.Append(PdfTokenReader.WriteName(name));
            text.Append(' ');
            text.Append(PdfTokenReader.Write(value));
        }

        text.Append(" /PageLabels << /Nums [ ");
        text.Append(pageIndex);
        text.Append(" << /P (");
        text.Append(label);
        text.Append(") >> ");
        text.Append(pageIndex + 1);
        text.Append(" << >> ] >> >>");
        return document.Append([new PdfObject(document.Root, text.ToString())]);
    }

    private static string SplitFolder(string path)
    {
        return Path.Combine(Path.GetDirectoryName(path)!, "Split");
    }

    private static int PageCount(string path)
    {
        using var document = PdfDocument.Load(new MemoryStream(File.ReadAllBytes(path)), leaveOpen: false);
        return document.PageCount;
    }

    private static string PageText(string path)
    {
        using var document = PdfDocument.Load(new MemoryStream(File.ReadAllBytes(path)), leaveOpen: false);
        return document.GetPage(0)!.ExtractText();
    }

    private static void Cleanup(string folder, string storePath)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }

        var directory = Path.GetDirectoryName(storePath);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, EnumChildProc callback, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

    private delegate bool EnumChildProc(IntPtr child, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
