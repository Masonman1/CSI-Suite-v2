using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class ModeButtonHighlight
{
    private readonly Window _window;
    private readonly DocumentPaneLayout _layout;
    private readonly Button _oneFullPage;
    private readonly Button _scrollingPages;
    private readonly Button _splitVertical;
    private readonly Button _splitHorizontal;
    private bool _subscribed;

    public ModeButtonHighlight(
        Window window,
        DocumentPaneLayout layout,
        Button oneFullPage,
        Button scrollingPages,
        Button splitVertical,
        Button splitHorizontal)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(oneFullPage);
        ArgumentNullException.ThrowIfNull(scrollingPages);
        ArgumentNullException.ThrowIfNull(splitVertical);
        ArgumentNullException.ThrowIfNull(splitHorizontal);
        _window = window;
        _layout = layout;
        _oneFullPage = oneFullPage;
        _scrollingPages = scrollingPages;
        _splitVertical = splitVertical;
        _splitHorizontal = splitHorizontal;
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
        MarkActive(_scrollingPages, _layout.IsContinuous);
        MarkActive(_oneFullPage, _layout.IsFitted);
        MarkActive(_splitVertical, _layout.IsSplitVertical);
        MarkActive(_splitHorizontal, _layout.IsSplit && !_layout.IsSplitVertical);
    }

    private void MarkActive(Button button, bool active)
    {
        button.Background = (Brush)_window.FindResource(active ? "App.ActiveTool" : "App.ToolBackground");
    }
}
