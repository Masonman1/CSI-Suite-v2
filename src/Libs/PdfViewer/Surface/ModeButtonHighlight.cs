using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class ModeButtonHighlight
{
    private readonly Window _window;
    private readonly DocumentPaneLayout _layout;
    private readonly Button _singlePage;
    private readonly Button _scrollingPages;
    private readonly Button _splitVertical;
    private readonly Button _splitHorizontal;
    private readonly Button _autoFit;
    private bool _subscribed;

    public ModeButtonHighlight(
        Window window,
        DocumentPaneLayout layout,
        Button singlePage,
        Button scrollingPages,
        Button splitVertical,
        Button splitHorizontal,
        Button autoFit)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(singlePage);
        ArgumentNullException.ThrowIfNull(scrollingPages);
        ArgumentNullException.ThrowIfNull(splitVertical);
        ArgumentNullException.ThrowIfNull(splitHorizontal);
        ArgumentNullException.ThrowIfNull(autoFit);
        _window = window;
        _layout = layout;
        _singlePage = singlePage;
        _scrollingPages = scrollingPages;
        _splitVertical = splitVertical;
        _splitHorizontal = splitHorizontal;
        _autoFit = autoFit;
        Mark();
    }

    internal void Subscribe()
    {
        if (_subscribed)
        {
            return;
        }

        _subscribed = true;
        _layout.SplitChanged += OnModeChanged;
        _layout.FocusChanged += OnModeChanged;
        _layout.PageChanged += OnModeChanged;
        _layout.ViewChanged += OnModeChanged;
    }

    internal void Unsubscribe()
    {
        if (!_subscribed)
        {
            return;
        }

        _subscribed = false;
        _layout.SplitChanged -= OnModeChanged;
        _layout.FocusChanged -= OnModeChanged;
        _layout.PageChanged -= OnModeChanged;
        _layout.ViewChanged -= OnModeChanged;
    }

    private void OnModeChanged(object? sender, EventArgs e)
    {
        Mark();
    }

    private void Mark()
    {
        MarkActive(_singlePage, _layout.Mode == ChromeViewMode.SinglePage);
        MarkActive(_splitHorizontal, _layout.Mode == ChromeViewMode.SplitHorizontal);
        MarkActive(_splitVertical, _layout.Mode == ChromeViewMode.SplitVertical);
        MarkActive(_scrollingPages, _layout.Mode == ChromeViewMode.Continuous);
        MarkActive(_autoFit, false);
    }

    private void MarkActive(Button button, bool active)
    {
        button.Background = (Brush)_window.FindResource(active ? "App.ActiveTool" : "App.ToolBackground");
    }
}
