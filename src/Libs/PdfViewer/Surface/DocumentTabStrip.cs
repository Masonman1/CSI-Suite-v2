using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class DocumentTabStrip
{
    private bool _quiet;

    public DocumentTabStrip()
    {
        Control = Create();
        Control.SelectionChanged += OnSelectionChanged;
        Control.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(OnPreviewMouseDown), true);
        Control.AddHandler(Button.ClickEvent, new RoutedEventHandler(OnButtonClick));
        Control.Loaded += OnLoaded;
    }

    public TabControl Control { get; }

    public int Count => Control.Items.Count;

    public event EventHandler<DocumentSession>? Selected;

    public event EventHandler<DocumentSession>? Closed;

    public event EventHandler? Activated;

    public void Add(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (Find(session) is not null)
        {
            return;
        }

        var selected = Control.SelectedItem;
        var item = new TabItem
        {
            Header = session,
            Tag = session
        };
        item.Loaded += OnItemLoaded;
        var quiet = _quiet;
        _quiet = true;
        try
        {
            Control.Items.Add(item);
            item.SetResourceReference(FrameworkElement.StyleProperty, "DocumentTabItem");
            ApplyHeight(item);
            Control.SelectedItem = selected;
        }
        finally
        {
            _quiet = quiet;
        }

        Refresh();
    }

    public void Drop(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (Find(session) is not TabItem item)
        {
            return;
        }

        item.Loaded -= OnItemLoaded;
        var quiet = _quiet;
        _quiet = true;
        try
        {
            Control.Items.Remove(item);
        }
        finally
        {
            _quiet = quiet;
        }
    }

    public TabItem? Find(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        foreach (var item in Items())
        {
            if (ReferenceEquals(item.Tag, session))
            {
                return item;
            }
        }

        return null;
    }

    public bool Has(DocumentSession session)
    {
        return Find(session) is not null;
    }

    public DocumentSession? SessionAt(int index)
    {
        if (index < 0 || index >= Control.Items.Count)
        {
            return null;
        }

        return SessionOf(Control.Items[index]);
    }

    public void Clear()
    {
        foreach (var item in Items())
        {
            item.Loaded -= OnItemLoaded;
        }

        var quiet = _quiet;
        _quiet = true;
        try
        {
            Control.Items.Clear();
        }
        finally
        {
            _quiet = quiet;
        }
    }

    public void Activate(DocumentSession? session)
    {
        var quiet = _quiet;
        _quiet = true;
        try
        {
            Control.SelectedItem = session is null ? null : Find(session);
        }
        finally
        {
            _quiet = quiet;
        }
    }

    public void Refresh()
    {
        foreach (var item in Items())
        {
            ApplyHeight(item);
        }
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_quiet || SessionOf(Control.SelectedItem) is not DocumentSession session)
        {
            return;
        }

        Activated?.Invoke(this, EventArgs.Empty);
        Selected?.Invoke(this, session);
    }

    private void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (CloseButtonFrom(e.OriginalSource as DependencyObject) is not null)
        {
            if (SessionFrom(e.OriginalSource as DependencyObject) is DocumentSession closing)
            {
                Closed?.Invoke(this, closing);
            }

            e.Handled = true;
            return;
        }

        if (SessionFrom(e.OriginalSource as DependencyObject) is null)
        {
            return;
        }

        Activated?.Invoke(this, EventArgs.Empty);
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not Button || SessionFrom(e.OriginalSource as DependencyObject) is not DocumentSession session)
        {
            return;
        }

        Closed?.Invoke(this, session);
        e.Handled = true;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Refresh();
    }

    private void OnItemLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is TabItem item)
        {
            item.ApplyTemplate();
            ApplyHeight(item);
        }
    }

    private void ApplyHeight(TabItem item)
    {
        if (Theme("App.NavControlHeight") is double height && Theme("App.BarPadding") is Thickness padding)
        {
            item.Height = height + padding.Top + padding.Bottom;
        }
    }

    private IEnumerable<TabItem> Items()
    {
        foreach (var entry in Control.Items)
        {
            if (entry is TabItem item)
            {
                yield return item;
            }
        }
    }

    private object? Theme(string key)
    {
        if (Control.TryFindResource(key) is object local)
        {
            return local;
        }

        return Application.Current?.TryFindResource(key);
    }

    private static TabControl Create()
    {
        var tabs = new TabControl();
        tabs.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/PdfViewer;component/Surface/DocumentTabs.xaml", UriKind.Relative)
        });
        tabs.SetResourceReference(FrameworkElement.StyleProperty, "DocumentTabControl");
        return tabs;
    }

    private static DocumentSession? SessionOf(object? entry)
    {
        return entry is TabItem item ? item.Tag as DocumentSession : null;
    }

    private static DocumentSession? SessionFrom(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is TabItem item)
            {
                return item.Tag as DocumentSession;
            }

            if (source is TabControl)
            {
                return null;
            }

            source = VisualTreeHelper.GetParent(source);
        }

        return null;
    }

    private static Button? CloseButtonFrom(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is Button button)
            {
                return button;
            }

            if (source is TabItem or TabControl)
            {
                return null;
            }

            source = VisualTreeHelper.GetParent(source);
        }

        return null;
    }
}
