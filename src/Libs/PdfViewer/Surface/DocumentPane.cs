using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal sealed class DocumentPane
{
    private readonly Dictionary<DocumentSession, DocumentViewState> _views = [];
    private readonly HashSet<DocumentSession> _hydrated = [];
    private readonly UIPersistence _store;
    private readonly string _key;
    private DocumentViewState _view = new();
    private DocumentSession? _session;
    private CancellationTokenSource? _render;
    private Task _persist = Task.CompletedTask;
    private bool _quiet;
    private bool _hand;
    private bool _select;
    private bool _text;
    private bool _zoomTool;
    private bool _space;
    private bool _record;

    public DocumentPane(Grid root, SurfacePageView page, UIPersistence store, string key)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrEmpty(key);
        Root = root;
        Page = page;
        _store = store;
        _key = key;
        Tabs = CreateTabs();
        Place(root, page, Tabs);
        Tabs.SelectionChanged += OnTabSelectionChanged;
        Tabs.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(OnTabPreviewMouseDown), true);
        Tabs.AddHandler(Button.ClickEvent, new RoutedEventHandler(OnTabButtonClick));
        Tabs.Loaded += OnTabsLoaded;
        Page.ViewChanged += OnViewChanged;
        Page.SelectionChanged += OnSelectionChanged;
        Page.DrawCaptureLost += OnDrawCaptureLost;
        Page.EditorEscape += OnEditorEscape;
        Page.PreviewMouseDown += OnPreviewMouseDown;
    }

    public Grid Root { get; }

    public SurfacePageView Page { get; }

    public TabControl Tabs { get; }

    public int TabCount => Tabs.Items.Count;

    public ViewHistory History { get; } = new();

    public DocumentSession? Session => _session;

    public DocumentViewState View => _view;

    public int Number => _view.Page;

    public Task Ready { get; private set; } = Task.CompletedTask;

    public bool IsEditing => Page.IsEditing;

    public void CommitOpenEditor()
    {
        Page.CommitOpenEditor();
    }

    public Action<int, PageSurface>? Attach { get; set; }

    public event EventHandler? Activated;

    public event EventHandler? PageChanged;

    public event EventHandler? SelectionChanged;

    public event EventHandler? DrawCaptureLost;

    public event EventHandler? EditorEscape;

    public event EventHandler? SessionChanged;

    public event EventHandler<DocumentSession>? TabClosed;

    public void Reset()
    {
        _quiet = true;
        CancelRender();
        DropHeld();
        Remember();
        Bind(null);
        _record = false;
        History.Clear();
        _views.Clear();
        _hydrated.Clear();
        _view.Clear();
        ClearTabs();
        Page.Clear();
        ActivateTab(null);
        Ready = Task.CompletedTask;
        _quiet = false;
    }

    public Task SaveAsync()
    {
        Remember();
        var pending = new List<(DocumentSession Session, DocumentViewState View)>();
        foreach (var pair in _views)
        {
            pending.Add((pair.Key, Copy(pair.Value)));
        }

        return SavePendingAsync(pending);
    }

    public PageViewState Read()
    {
        return new PageViewState(_view.Page, Page.Zoom(), Page.Center());
    }

    public void AddTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (HasTab(session))
        {
            return;
        }

        AddTabItem(session);
        session.DirtyChanged -= OnDirtyChanged;
        session.DirtyChanged += OnDirtyChanged;
        ActivateTab(_session);
        RefreshTabs();
    }

    public bool HasTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return FindTab(session) is not null;
    }

    public DocumentSession? SessionAt(int index)
    {
        if (index < 0 || index >= Tabs.Items.Count)
        {
            return null;
        }

        return SessionOf(Tabs.Items[index]);
    }

    public void RefreshTabs()
    {
        foreach (var item in TabItems())
        {
            ApplyTabHeight(item);
            RefreshHeader(item);
        }
    }

    public void DropTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!HasTab(session))
        {
            return;
        }

        var showing = ReferenceEquals(_session, session);
        session.DirtyChanged -= OnDirtyChanged;
        RemoveTabItem(session);
        if (showing)
        {
            Remember();
        }

        if (_views.TryGetValue(session, out var dropping))
        {
            QueuePersist(session, Copy(dropping));
        }

        _views.Remove(session);
        _hydrated.Remove(session);
        if (!showing)
        {
            return;
        }

        CancelRender();
        DropHeld();
        Bind(null);
        History.Clear();
        Page.Clear();
        if (SessionAt(0) is DocumentSession next)
        {
            Select(next);
            return;
        }

        ActivateTab(null);
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Select(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!HasTab(session))
        {
            AddTab(session);
        }

        if (ReferenceEquals(_session, session) && _view.Page > 0)
        {
            ActivateTab(session);
            return;
        }

        var outgoing = _session;
        Remember();
        Bind(session);
        ActivateTab(session);
        SessionChanged?.Invoke(this, EventArgs.Empty);
        Ready = SelectAsync(session, outgoing);
    }

    public void Show(DocumentSession session, int page, bool record)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (page < 1 || page > session.PageCount)
        {
            return;
        }

        Bind(session);
        if (_hydrated.Contains(session))
        {
            Ready = PresentSingle(session, page, record);
        }
        else
        {
            Ready = ShowAsync(session, page, record);
        }

        ActivateTab(session);
    }

    public void Restore(DocumentSession session, PageViewState state)
    {
        ArgumentNullException.ThrowIfNull(session);
        Bind(session);
        Ready = RestoreAsync(session, state);
        ActivateTab(session);
    }

    public void ShowFitted(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_view.Page < 1)
        {
            return;
        }

        Bind(session);
        var view = Page.RenderSize;
        if (view.Width <= 0 || view.Height <= 0)
        {
            view = Root.RenderSize;
        }

        Page.Fit(session.PageSize(_view.Page), view);
    }

    public void ApplyView(DocumentSession session, PageViewState? historical = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_view.Page < 1)
        {
            return;
        }

        Bind(session);
        Root.UpdateLayout();
        Page.UpdateLayout();
        _quiet = true;
        try
        {
            if (historical is { } state)
            {
                Page.PlaceCenter(state.Scale, state.Center);
                return;
            }

            if (_view.TryGet(_view.Page, out var saved))
            {
                Page.PlaceCenter(saved.Scale, saved.Center);
                return;
            }

            ShowFitted(session);
            var view = Page.RenderSize;
            if (view.Width <= 0 || view.Height <= 0)
            {
                return;
            }

            var size = session.PageSize(_view.Page);
            _view.Write(new PageViewState(_view.Page, Page.Zoom(), new Point(size.Width / 2, size.Height / 2)));
        }
        finally
        {
            _quiet = false;
        }
    }

    public void ZoomIn()
    {
        Page.ZoomIn();
    }

    public void ZoomOut()
    {
        Page.ZoomOut();
    }

    public void FitWidth(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        Page.FitWidth();
    }

    public void ApplyTools(bool hand, bool select, bool text, bool zoom)
    {
        _hand = hand;
        _select = select;
        _text = text;
        _zoomTool = zoom;
        Page.SetHand(_hand);
        Page.SetSelect(_select);
        Page.SetTextSelect(_text);
        Page.SetZoomTool(_zoomTool);
        Page.SetSpace(_space);
        if (text)
        {
            SupplyText();
        }
    }

    public void SetSpace(bool down)
    {
        _space = down;
        Page.SetSpace(down);
    }

    public void AttachShown()
    {
        if (_session is null || _view.Page < 1)
        {
            return;
        }

        Attach?.Invoke(_view.Page, _session.Page(_view.Page));
    }

    public string SelectedText()
    {
        return Page.SelectedText;
    }

    public void FocusPage()
    {
        Page.Focus();
    }

    public void Remember()
    {
        if (_session is null || _view.Page < 1)
        {
            return;
        }

        _view.Write(Read());
    }

    public void Forget(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.DirtyChanged -= OnDirtyChanged;
        if (ReferenceEquals(_session, session))
        {
            Remember();
        }

        if (_views.TryGetValue(session, out var dropping))
        {
            QueuePersist(session, Copy(dropping));
        }

        _views.Remove(session);
        _hydrated.Remove(session);
        RemoveTabItem(session);
        if (ReferenceEquals(_session, session))
        {
            CancelRender();
            DropHeld();
            Bind(null);
            History.Clear();
            Page.Clear();
            ActivateTab(null);
        }
    }

    private async Task SelectAsync(DocumentSession session, DocumentSession? outgoing)
    {
        if (outgoing is not null && _views.TryGetValue(outgoing, out var previous))
        {
            await PersistAsync(outgoing, previous).ConfigureAwait(true);
        }

        await HydrateAsync(session).ConfigureAwait(true);
        var saved = StateFor(session);
        if (saved.Page >= 1 && saved.Page <= session.PageCount && saved.TryGet(saved.Page, out var state))
        {
            await PresentSingle(session, state.Page, record: false, state).ConfigureAwait(true);
            ActivateTab(session);
            SessionChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        await PresentSingle(session, 1, record: true).ConfigureAwait(true);
        ActivateTab(session);
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task ShowAsync(DocumentSession session, int page, bool record)
    {
        await HydrateAsync(session).ConfigureAwait(true);
        await PresentSingle(session, page, record).ConfigureAwait(true);
    }

    private async Task RestoreAsync(DocumentSession session, PageViewState state)
    {
        await HydrateAsync(session).ConfigureAwait(true);
        await PresentSingle(session, state.Page, record: false, state).ConfigureAwait(true);
    }

    private async Task PresentSingle(DocumentSession session, int page, bool record, PageViewState? historical = null)
    {
        var outgoingSession = _session;
        var outgoingPage = _view.Page;
        Bind(session);
        _view.Show(page);
        if (!ReferenceEquals(outgoingSession, session) || outgoingPage != page)
        {
            if (outgoingSession is not null && outgoingPage > 0)
            {
                outgoingSession.Drop(outgoingPage);
                outgoingSession.Abandon(outgoingPage);
            }

            session.Hold(_view.Page);
        }

        var surface = session.Page(_view.Page);
        Page.Show(surface);
        _record = record;
        PageChanged?.Invoke(this, EventArgs.Empty);
        CancelRender();
        _render = new CancellationTokenSource();
        await FinishShowAsync(session, _view.Page, surface, _render.Token, historical).ConfigureAwait(true);
    }

    private async Task FinishShowAsync(DocumentSession session, int page, PageSurface surface, CancellationToken cancellationToken, PageViewState? historical)
    {
        await session.EnsureRenderedAsync(page, cancellationToken);
        if (cancellationToken.IsCancellationRequested || _view.Page != page)
        {
            return;
        }

        IReadOnlyList<PageFragment>? fragments = null;
        if (_text || HasHighlight(surface))
        {
            fragments = await session.FragmentsAsync(page);
        }

        await Page.Dispatcher.InvokeAsync(() =>
        {
            if (cancellationToken.IsCancellationRequested || _view.Page != page)
            {
                return;
            }

            if (fragments is not null)
            {
                Page.SetFragments(fragments);
            }

            Attach?.Invoke(page, surface);
            ApplyView(session, historical);
            if (_record)
            {
                History.Push(Read());
            }

        }).Task.ConfigureAwait(true);
    }

    private void OnViewChanged(object? sender, EventArgs e)
    {
        if (_quiet)
        {
            return;
        }

        if (_session is not null && _view.Page > 0)
        {
            _view.Write(Read());
            Remember();
        }

        History.Push(Read());
    }

    private void Bind(DocumentSession? session)
    {
        _session = session;
        _view = session is null ? new DocumentViewState() : StateFor(session);
    }

    private DocumentViewState StateFor(DocumentSession session)
    {
        if (!_views.TryGetValue(session, out var state))
        {
            state = new DocumentViewState();
            _views.Add(session, state);
        }

        return state;
    }

    private async Task HydrateAsync(DocumentSession session)
    {
        var state = StateFor(session);
        if (!_hydrated.Add(session))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(session.Path))
        {
            await DocumentViewStore.LoadAsync(_store, _key, session.Path, state).ConfigureAwait(true);
        }
    }

    private async Task SavePendingAsync(List<(DocumentSession Session, DocumentViewState View)> pending)
    {
        await _persist.ConfigureAwait(true);
        foreach (var item in pending)
        {
            await PersistAsync(item.Session, item.View).ConfigureAwait(true);
        }
    }

    private Task PersistAsync(DocumentSession session, DocumentViewState view)
    {
        if (string.IsNullOrWhiteSpace(session.Path))
        {
            return Task.CompletedTask;
        }

        return DocumentViewStore.SaveAsync(_store, _key, session.Path, view);
    }

    private static DocumentViewState Copy(DocumentViewState view)
    {
        var copy = new DocumentViewState();
        copy.Load(view.Page, view.Zoom, view.Center, view.Snapshot());
        return copy;
    }

    private void QueuePersist(DocumentSession session, DocumentViewState view)
    {
        _persist = PersistAfterAsync(_persist, session, view);
    }

    private async Task PersistAfterAsync(Task previous, DocumentSession session, DocumentViewState view)
    {
        await previous.ConfigureAwait(true);
        await PersistAsync(session, view).ConfigureAwait(true);
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        SelectionChanged?.Invoke(sender, e);
    }

    private void OnDrawCaptureLost(object? sender, EventArgs e)
    {
        DrawCaptureLost?.Invoke(this, EventArgs.Empty);
    }

    private void OnEditorEscape(object? sender, EventArgs e)
    {
        EditorEscape?.Invoke(this, EventArgs.Empty);
    }

    private void OnPreviewMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        Activated?.Invoke(this, EventArgs.Empty);
    }

    private void OnTabSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_quiet || SessionOf(Tabs.SelectedItem) is not DocumentSession session)
        {
            return;
        }

        Activated?.Invoke(this, EventArgs.Empty);
        Select(session);
    }

    private void OnTabPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (CloseButtonFrom(e.OriginalSource as DependencyObject) is not null)
        {
            if (SessionFrom(e.OriginalSource as DependencyObject) is DocumentSession closing)
            {
                TabClosed?.Invoke(this, closing);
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

    private void OnTabButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not Button || SessionFrom(e.OriginalSource as DependencyObject) is not DocumentSession session)
        {
            return;
        }

        TabClosed?.Invoke(this, session);
        e.Handled = true;
    }

    private void OnTabsLoaded(object sender, RoutedEventArgs e)
    {
        RefreshTabs();
    }

    private void OnDirtyChanged(object? sender, EventArgs e)
    {
        RefreshTabs();
    }

    private static bool HasHighlight(PageSurface surface)
    {
        foreach (var item in surface.Layer.Items)
        {
            if (item is HighlightMarkup)
            {
                return true;
            }
        }

        return false;
    }

    private void SupplyText()
    {
        if (_session is null || _view.Page < 1)
        {
            return;
        }

        _ = SupplyTextAsync();
    }

    private async Task SupplyTextAsync()
    {
        if (_session is null || _view.Page < 1)
        {
            return;
        }

        var pageFragments = await _session.FragmentsAsync(_view.Page);
        await Page.Dispatcher.InvokeAsync(() => Page.SetFragments(pageFragments)).Task.ConfigureAwait(true);
    }

    private void CancelRender()
    {
        if (_render is null)
        {
            return;
        }

        _render.Cancel();
        _render.Dispose();
        _render = null;
    }

    private void DropHeld()
    {
        if (_session is null)
        {
            return;
        }

        if (_view.Page > 0)
        {
            _session.Drop(_view.Page);
        }
    }

    private static void Place(Grid root, SurfacePageView page, TabControl tabs)
    {
        root.RowDefinitions.Clear();
        root.ColumnDefinitions.Clear();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        if (!root.Children.Contains(tabs))
        {
            root.Children.Insert(0, tabs);
        }

        Grid.SetRow(tabs, 0);
        Grid.SetColumn(tabs, 0);
        foreach (UIElement child in root.Children)
        {
            if (ReferenceEquals(child, tabs))
            {
                continue;
            }

            Grid.SetRow(child, 1);
            Grid.SetColumn(child, 0);
        }
    }

    private static TabControl CreateTabs()
    {
        var tabs = new TabControl();
        tabs.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/PdfViewer;component/Surface/DocumentTabs.xaml", UriKind.Relative)
        });
        tabs.SetResourceReference(FrameworkElement.StyleProperty, "DocumentTabControl");
        return tabs;
    }

    private void AddTabItem(DocumentSession session)
    {
        var item = new TabItem
        {
            Header = session,
            Tag = session
        };
        item.Loaded += OnTabItemLoaded;
        var quiet = _quiet;
        _quiet = true;
        try
        {
            Tabs.Items.Add(item);
            item.SetResourceReference(FrameworkElement.StyleProperty, "DocumentTabItem");
            ApplyTabHeight(item);
        }
        finally
        {
            _quiet = quiet;
        }
    }

    private void RemoveTabItem(DocumentSession session)
    {
        if (FindTab(session) is not TabItem item)
        {
            return;
        }

        item.Loaded -= OnTabItemLoaded;
        var quiet = _quiet;
        _quiet = true;
        try
        {
            Tabs.Items.Remove(item);
        }
        finally
        {
            _quiet = quiet;
        }
    }

    private void ClearTabs()
    {
        foreach (var item in TabItems())
        {
            item.Loaded -= OnTabItemLoaded;
        }

        var quiet = _quiet;
        _quiet = true;
        try
        {
            Tabs.Items.Clear();
        }
        finally
        {
            _quiet = quiet;
        }
    }

    private void ActivateTab(DocumentSession? session)
    {
        var quiet = _quiet;
        _quiet = true;
        try
        {
            Tabs.SelectedItem = session is null ? null : FindTab(session);
        }
        finally
        {
            _quiet = quiet;
        }
    }

    private TabItem? FindTab(DocumentSession session)
    {
        foreach (var item in TabItems())
        {
            if (ReferenceEquals(item.Tag, session))
            {
                return item;
            }
        }

        return null;
    }

    private IEnumerable<TabItem> TabItems()
    {
        foreach (var entry in Tabs.Items)
        {
            if (entry is TabItem item)
            {
                yield return item;
            }
        }
    }

    private void OnTabItemLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is TabItem item)
        {
            ApplyTabHeight(item);
            RefreshHeader(item);
        }
    }

    private void ApplyTabHeight(TabItem item)
    {
        if (Theme("App.NavControlHeight") is double height && Theme("App.BarPadding") is Thickness padding)
        {
            item.Height = height + padding.Top + padding.Bottom;
        }
    }

    private static void RefreshHeader(TabItem item)
    {
        if (item.Tag is not DocumentSession session || HeaderRoot(item) is not Panel header)
        {
            return;
        }

        foreach (var child in header.Children)
        {
            if (child is TextBlock mark && mark.Text == "*")
            {
                mark.Visibility = session.IsDirty ? Visibility.Visible : Visibility.Collapsed;
            }
        }
    }

    private static Panel? HeaderRoot(TabItem item)
    {
        item.ApplyTemplate();
        return FindHeader(item);
    }

    private static Panel? FindHeader(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is StackPanel panel && panel.Children.Count >= 3)
            {
                return panel;
            }

            if (FindHeader(child) is Panel nested)
            {
                return nested;
            }
        }

        return null;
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

    private object? Theme(string key)
    {
        if (Tabs.TryFindResource(key) is object local)
        {
            return local;
        }

        return Application.Current?.TryFindResource(key);
    }
}
