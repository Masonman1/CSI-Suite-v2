using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Common.UI;

namespace PdfViewer.Surface;

internal sealed class SplitDocumentLaunch
{
    private const int FirstPage = 1;
    private const string FolderName = "Split";
    private const string NoPath = "The document has no file path.";
    private const string Caption = "Split document";

    private readonly Window _window;
    private readonly DocumentPaneLayout _layout;
    private readonly Action<string> _report;

    public SplitDocumentLaunch(
        Window window,
        MenuItem menu,
        PagesPanel pages,
        DocumentPaneLayout layout,
        Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(report);
        _window = window;
        _layout = layout;
        _report = report;
        menu.Click += OnMenu;
        pages.SplitDocument += OnThumbnails;
    }

    internal static string CountText(int count)
    {
        return count.ToString(CultureInfo.InvariantCulture) + " files created";
    }

    private void OnMenu(object sender, RoutedEventArgs e)
    {
        DiscardedTaskFault.Observe(SplitAsync(), _window.Dispatcher, _report);
    }

    private void OnThumbnails()
    {
        DiscardedTaskFault.Observe(SplitAsync(), _window.Dispatcher, _report);
    }

    private async Task SplitAsync()
    {
        if (_layout.FocusSession is not DocumentSession session || session.PageCount < FirstPage)
        {
            return;
        }

        if (!session.HasPath)
        {
            _report(NoPath);
            return;
        }

        var directory = Path.GetDirectoryName(session.Path);
        if (string.IsNullOrWhiteSpace(directory))
        {
            _report(NoPath);
            return;
        }

        var count = WritePages(session, directory);
        MessageBox.Show(_window, CountText(count), Caption);
        _report(string.Empty);
        await Task.CompletedTask;
    }

    private static int WritePages(DocumentSession session, string directory)
    {
        var folder = Path.Combine(directory, FolderName);
        Directory.CreateDirectory(folder);
        var labels = PageLabels.Read(session.RequirePdf());
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var visual = FirstPage; visual <= session.PageCount; visual++)
        {
            var identity = session.IdentityAt(visual - FirstPage);
            var label = identity >= FirstPage && identity <= labels.Count ? labels[identity - FirstPage] : string.Empty;
            var bookmark = BookmarkDestinations.TitleAt(session.Bookmarks, visual);
            var name = SplitDocumentName.FileName(label, bookmark, visual, used);
            File.WriteAllBytes(Path.Combine(folder, name), session.Extract([visual]));
        }

        return session.PageCount;
    }
}
