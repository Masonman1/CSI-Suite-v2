using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class DocumentTabStrip : Border
{
    private readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal };

    public DocumentTabStrip()
    {
        Child = _tabs;
        ApplyChrome();
        Loaded += OnLoaded;
    }

    public event EventHandler<DocumentSession>? Picked;

    public event EventHandler<DocumentSession>? CloseRequested;

    public int Count => _tabs.Children.Count;

    public bool Contains(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return Find(session) is not null;
    }

    public DocumentSession? SessionAt(int index)
    {
        if (index < 0 || index >= _tabs.Children.Count)
        {
            return null;
        }

        return TabAt(index).Session;
    }

    public void Add(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (Contains(session))
        {
            return;
        }

        var tab = new DocumentTab(session);
        tab.Picked += OnPicked;
        tab.Closed += OnClosed;
        _tabs.Children.Add(tab);
        tab.Apply(false);
    }

    public void Remove(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (Find(session) is not DocumentTab tab)
        {
            return;
        }

        tab.Picked -= OnPicked;
        tab.Closed -= OnClosed;
        tab.Detach();
        _tabs.Children.Remove(tab);
    }

    public void Activate(DocumentSession? session)
    {
        foreach (var tab in Tabs())
        {
            tab.Apply(session is not null && ReferenceEquals(tab.Session, session));
        }
    }

    public void Refresh()
    {
        foreach (var tab in Tabs())
        {
            tab.Refresh();
        }
    }

    public void Clear()
    {
        foreach (var tab in Tabs())
        {
            tab.Picked -= OnPicked;
            tab.Closed -= OnClosed;
            tab.Detach();
        }

        _tabs.Children.Clear();
    }

    private DocumentTab? Find(DocumentSession session)
    {
        foreach (var tab in Tabs())
        {
            if (ReferenceEquals(tab.Session, session))
            {
                return tab;
            }
        }

        return null;
    }

    private IEnumerable<DocumentTab> Tabs()
    {
        foreach (var child in _tabs.Children)
        {
            if (child is DocumentTab tab)
            {
                yield return tab;
            }
        }
    }

    private DocumentTab TabAt(int index)
    {
        return (DocumentTab)_tabs.Children[index];
    }

    private void OnPicked(object? sender, EventArgs e)
    {
        if (sender is DocumentTab tab)
        {
            Picked?.Invoke(this, tab.Session);
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (sender is DocumentTab tab)
        {
            CloseRequested?.Invoke(this, tab.Session);
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ApplyChrome();
    }

    private void ApplyChrome()
    {
        if (Theme("App.ChromeBackground") is Brush background)
        {
            Background = background;
        }

        if (Theme("App.Border") is Brush border)
        {
            BorderBrush = border;
        }

        if (Theme("App.PaneTabBorder") is Thickness thickness)
        {
            BorderThickness = thickness;
        }
    }

    private object? Theme(string key)
    {
        if (TryFindResource(key) is object local)
        {
            return local;
        }

        return Application.Current?.TryFindResource(key);
    }
}
