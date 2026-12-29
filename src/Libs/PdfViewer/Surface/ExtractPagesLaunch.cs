using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Common.Core;
using Common.UI;

namespace PdfViewer.Surface;

internal sealed class ExtractPagesLaunch
{
    private const int FirstPage = 1;

    private readonly Window _window;
    private readonly PagesPanel _pages;
    private readonly DocumentPaneLayout _layout;
    private readonly DocumentOpenSave _openSave;
    private readonly Dispatcher _dispatcher;
    private readonly Action<string> _report;

    public ExtractPagesLaunch(
        Window window,
        MenuItem menu,
        PagesPanel pages,
        DocumentPaneLayout layout,
        DocumentOpenSave openSave,
        Dispatcher dispatcher,
        Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(openSave);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(report);
        _window = window;
        _pages = pages;
        _layout = layout;
        _openSave = openSave;
        _dispatcher = dispatcher;
        _report = report;
        menu.Click += OnMenu;
        _pages.ExtractPages += OnThumbnails;
    }

    internal void OpenFromMenu()
    {
        if (!TrySession(out var session, out var current))
        {
            return;
        }

        Open(session, current, _pages.SelectedPages(), ExtractPagesChoice.CurrentPage);
    }

    internal void OpenFromThumbnails(IReadOnlyList<int> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        if (!TrySession(out var session, out var current))
        {
            return;
        }

        Open(session, current, pages, ExtractPagesChoice.SelectedThumbnails);
    }

    private void OnMenu(object sender, RoutedEventArgs e)
    {
        OpenFromMenu();
    }

    private void OnThumbnails(IReadOnlyList<int> pages)
    {
        OpenFromThumbnails(pages);
    }

    private void Open(DocumentSession session, int current, IReadOnlyList<int> selected, ExtractPagesChoice choice)
    {
        var dialog = new ExtractPagesDialog(session.PageCount, current, selected, choice)
        {
            Owner = _window
        };
        if (dialog.ShowDialog() != true || !dialog.TryPages(out var pages))
        {
            return;
        }

        DiscardedTaskFault.Observe(_openSave.OpenExtractAsync(session, pages, dialog.DocumentName), _dispatcher, _report);
    }

    private bool TrySession(out DocumentSession session, out int current)
    {
        session = null!;
        current = 0;
        if (_layout.FocusSession is not DocumentSession focused || focused.PageCount < FirstPage)
        {
            return false;
        }

        var identity = _layout.FocusNumber;
        var index = focused.IndexOf(identity);
        if (index < 0)
        {
            return false;
        }

        session = focused;
        current = index + FirstPage;
        return true;
    }
}
