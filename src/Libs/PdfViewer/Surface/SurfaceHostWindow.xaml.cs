using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Common.Core;
using Common.UI;
using Microsoft.Win32;

namespace PdfViewer;

public partial class SurfaceHostWindow : Window
{
    private const int FirstPage = 1;
    private const string PdfFilter = "PDF files (*.pdf)|*.pdf";
    private const string StampFilter = "Stamp files (*.png;*.pdf)|*.png;*.pdf";

    private readonly UIPersistence _persistence;
    private readonly WindowPlacement _placement;
    private DocumentSession? _session;
    private SurfaceToolDefaults? _active;
    private StampLibrary? _stamps;
    private StampSource? _stamp;
    private DocumentPane? _primary;
    private DocumentPane? _second;
    private DocumentPane? _focus;
    private SurfaceToolKind _kind = SurfaceToolKind.Rectangle;
    private Task _switching = Task.CompletedTask;
    private Task _placementSaved = Task.CompletedTask;
    private string? _afterTools;
    private int _pageNumber;
    private bool _refreshing;
    private bool _textMode;
    private bool _zoomMode;
    private bool _thumbQueued;

    internal Task PlacementSaved => _placementSaved;

    internal DocumentSession? Session => _session;

    public SurfaceHostWindow(UIPersistence persistence, WindowPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(placement);
        _persistence = persistence;
        _placement = placement;
        InitializeComponent();
        WindowBounds.Apply(this, placement);
        _primary = new DocumentPane(PrimaryPane, PageView, PrimaryScroll, PrimaryPages, (Thickness)FindResource("App.BarPadding"));
        _primary.Attach = AttachShown;
        _primary.Activated += OnPaneActivated;
        _primary.PageChanged += OnPaneChanged;
        _primary.SelectionChanged += OnSelectionChanged;
        _focus = _primary;
        PreviewKeyDown += OnPreviewKeyDown;
        PreviewKeyUp += OnPreviewKeyUp;
        PageList.ItemContainerGenerator.StatusChanged += OnPageContainers;
        PageList.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnPageListScroll));
        PageList.LayoutUpdated += OnPageListLayout;
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    internal void Report(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        Fault.Text = message;
    }

    internal void ReportAfterTools(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        _afterTools = message;
    }

    internal Task LoadSampleAsync()
    {
        return OpenDocumentAsync(Path.Combine(AppContext.BaseDirectory, "sample.pdf"));
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await SwitchToolAsync(SurfaceToolKind.Rectangle);
        if (_afterTools is not null)
        {
            Report(_afterTools);
        }
    }

    private async void OnOpen(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open",
            Filter = PdfFilter,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            await OpenDocumentAsync(dialog.FileName);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
        }
    }

    public async Task OpenDocumentAsync(string path)
    {
        if (_active is null && !await SwitchToolAsync(_kind))
        {
            return;
        }

        DocumentSession? session = new DocumentSession();
        try
        {
            await session.LoadAsync(path);
            if (session.PageCount < FirstPage)
            {
                Fault.Text = "The document has no pages.";
                return;
            }

            var opened = session;
            session = _session;
            _session = opened;
            CloseSplit();
            _focus = _primary;
            _primary?.Reset();
            _pageNumber = 0;
            FillNavigation();
            ShowPage(FirstPage);
            if (_primary is not null)
            {
                await _primary.Ready;
            }

            EnableNavigation();
            Fault.Text = string.Empty;
        }
        catch (IOException ex)
        {
            ShowFault(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidDataException ex)
        {
            ShowFault(ex);
        }
        catch (NotSupportedException ex)
        {
            ShowFault(ex);
        }
        catch (FormatException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidOperationException ex)
        {
            ShowFault(ex);
        }
        finally
        {
            session?.Dispose();
        }
    }

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session || string.IsNullOrWhiteSpace(session.Path))
        {
            return;
        }

        try
        {
            await session.SaveAsync();
            Fault.Text = string.Empty;
        }
        catch (IOException ex)
        {
            ShowFault(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidDataException ex)
        {
            ShowFault(ex);
        }
        catch (NotSupportedException ex)
        {
            ShowFault(ex);
        }
        catch (FormatException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidOperationException ex)
        {
            ShowFault(ex);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            ShowFault(ex);
        }
    }

    private void OnExit(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        if (CurrentPage() is PageSurface page)
        {
            page.DeleteSelected();
        }
    }

    private void OnFirstPage(object sender, RoutedEventArgs e)
    {
        ShowPage(FirstPage);
    }

    private void OnPreviousPage(object sender, RoutedEventArgs e)
    {
        ShowPage(_pageNumber - 1);
    }

    private void OnNextPage(object sender, RoutedEventArgs e)
    {
        ShowPage(_pageNumber + 1);
    }

    private void OnLastPage(object sender, RoutedEventArgs e)
    {
        if (_session is DocumentSession session)
        {
            ShowPage(session.PageCount);
        }
    }

    private void OnPageFieldKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        ApplyPageField();
        e.Handled = true;
    }

    private void OnPageField(object sender, RoutedEventArgs e)
    {
        ApplyPageField();
    }

    private void OnZoomIn(object sender, RoutedEventArgs e)
    {
        _focus?.ZoomIn();
    }

    private void OnZoomOut(object sender, RoutedEventArgs e)
    {
        _focus?.ZoomOut();
    }

    private void OnFitWidth(object sender, RoutedEventArgs e)
    {
        if (_session is DocumentSession session)
        {
            _focus?.FitWidth(session);
        }
    }

    private void OnUnsplit(object sender, RoutedEventArgs e)
    {
        CloseSplit();
        _focus?.FocusPage();
    }

    private void OnSplitVertical(object sender, RoutedEventArgs e)
    {
        Split(vertical: true);
    }

    private void OnSplitHorizontal(object sender, RoutedEventArgs e)
    {
        Split(vertical: false);
    }

    private void OnOneFullPage(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        _focus?.ShowFitted(session);
        _focus?.FocusPage();
    }

    private void OnScrollingPages(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        _focus?.EnterScroll(session);
        _focus?.FocusPage();
    }

    private void OnSelectText(object sender, RoutedEventArgs e)
    {
        _textMode = true;
        _zoomMode = false;
        ApplyInteraction();
    }

    private void OnZoomTool(object sender, RoutedEventArgs e)
    {
        _zoomMode = true;
        _textMode = false;
        ApplyInteraction();
    }

    private void OnPreviousView(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session || _focus is not DocumentPane pane || !pane.History.TryPrevious(out var state))
        {
            return;
        }

        pane.Restore(session, state);
        _focus.FocusPage();
    }

    private void OnNextView(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session || _focus is not DocumentPane pane || !pane.History.TryNext(out var state))
        {
            return;
        }

        pane.Restore(session, state);
        _focus.FocusPage();
    }

    private void OnTogglePane(object sender, RoutedEventArgs e)
    {
        var open = SidePane.Visibility != Visibility.Visible;
        SidePane.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        PaneToggle.Content = open ? "Hide" : "Pages";
    }

    private void OnPageSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshing || PageList.SelectedItem is not int page)
        {
            return;
        }

        ShowPage(page);
    }

    private void OnBookmarkSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (_refreshing || e.NewValue is not TreeViewItem item || item.Tag is not int page)
        {
            return;
        }

        ShowPage(page);
    }

    private void ShowPage(int page)
    {
        if (_session is not DocumentSession session || page < FirstPage || page > session.PageCount || page == _pageNumber)
        {
            return;
        }

        if (_focus is not DocumentPane pane)
        {
            return;
        }

        pane.Show(session, page, record: true);
        ShowProperties();
        EnableNavigation();
        pane.FocusPage();
    }

    private void OnPaneActivated(object? sender, EventArgs e)
    {
        if (sender is not DocumentPane pane || pane == _focus)
        {
            return;
        }

        _focus = pane;
        SyncChrome();
        ShowProperties();
        pane.FocusPage();
    }

    private void OnPaneChanged(object? sender, EventArgs e)
    {
        if (sender == _focus)
        {
            SyncChrome();
        }
    }

    private void SyncChrome()
    {
        if (_session is not DocumentSession session || _focus is not DocumentPane pane || pane.Number < FirstPage)
        {
            return;
        }

        var page = pane.Number;
        _pageNumber = page;
        _refreshing = true;
        PageField.Text = page.ToString(CultureInfo.InvariantCulture);
        PageLabel.Text = string.Create(CultureInfo.InvariantCulture, $"/ {session.PageCount}");
        if (page - FirstPage < PageList.Items.Count)
        {
            PageList.SelectedIndex = page - FirstPage;
        }

        var hasPrevious = page > FirstPage;
        var hasNext = page < session.PageCount;
        FirstPageButton.IsEnabled = hasPrevious;
        PreviousPageButton.IsEnabled = hasPrevious;
        NextPageButton.IsEnabled = hasNext;
        LastPageButton.IsEnabled = hasNext;
        PageField.IsEnabled = true;
        SaveButton.IsEnabled = true;
        _refreshing = false;
    }

    private void EnableNavigation()
    {
        SelectTextButton.IsEnabled = true;
        ZoomToolButton.IsEnabled = true;
        OneFullPageButton.IsEnabled = true;
        ScrollingPagesButton.IsEnabled = true;
        SplitVerticalButton.IsEnabled = true;
        SplitHorizontalButton.IsEnabled = true;
        UnsplitButton.IsEnabled = true;
        PreviousViewButton.IsEnabled = true;
        NextViewButton.IsEnabled = true;
    }

    private void Split(bool vertical)
    {
        if (_session is not DocumentSession session || _focus is null || _primary is null)
        {
            return;
        }

        var created = _second is null;
        if (_second is null)
        {
            _second = CreatePane();
            DocumentGrid.Children.Add(_second.Root);
            _second.Seed(_focus.Read());
            _second.Show(session, _focus.Number, record: true);
            _focus = _second;
            SyncChrome();
        }

        LayoutSplit(vertical);
        ApplyInteraction();
        if (created)
        {
            _second.FocusPage();
            return;
        }

        _focus?.FocusPage();
    }

    private DocumentPane CreatePane()
    {
        var page = new SurfacePageView();
        var pages = new StackPanel();
        var scroll = new ScrollViewer
        {
            Visibility = Visibility.Collapsed,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = (Brush)FindResource("App.DocumentBackground"),
            Content = pages
        };
        var root = new Grid();
        root.Children.Add(page);
        root.Children.Add(scroll);
        var pane = new DocumentPane(root, page, scroll, pages, (Thickness)FindResource("App.BarPadding"));
        pane.Attach = AttachShown;
        pane.Activated += OnPaneActivated;
        pane.PageChanged += OnPaneChanged;
        pane.SelectionChanged += OnSelectionChanged;
        return pane;
    }

    private void LayoutSplit(bool vertical)
    {
        if (_primary is null || _second is null)
        {
            return;
        }

        DocumentGrid.RowDefinitions.Clear();
        DocumentGrid.ColumnDefinitions.Clear();
        if (vertical)
        {
            DocumentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            DocumentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(_primary.Root, 0);
            Grid.SetColumn(_second.Root, 1);
            Grid.SetRow(_primary.Root, 0);
            Grid.SetRow(_second.Root, 0);
            return;
        }

        DocumentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        DocumentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_primary.Root, 0);
        Grid.SetRow(_second.Root, 1);
        Grid.SetColumn(_primary.Root, 0);
        Grid.SetColumn(_second.Root, 0);
    }

    private void CloseSplit()
    {
        if (_second is null || _primary is null)
        {
            return;
        }

        _second.Activated -= OnPaneActivated;
        _second.PageChanged -= OnPaneChanged;
        _second.SelectionChanged -= OnSelectionChanged;
        _second.Reset();
        DocumentGrid.Children.Remove(_second.Root);
        DocumentGrid.RowDefinitions.Clear();
        DocumentGrid.ColumnDefinitions.Clear();
        Grid.SetRow(_primary.Root, 0);
        Grid.SetColumn(_primary.Root, 0);
        _second = null;
        if (_focus != _primary)
        {
            _focus = _primary;
            SyncChrome();
            ShowProperties();
        }
    }

    private async void OnSelect(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Select);
    }

    private async void OnHand(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Hand);
    }

    private async void OnRectangle(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Rectangle);
    }

    private async void OnLine(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Line);
    }

    private async void OnTextBox(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.TextBox);
    }

    private async void OnTypewriter(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Typewriter);
    }

    private async void OnCallout(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Callout);
    }

    private async void OnStamp(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Stamp);
    }

    private async void OnHighlight(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Highlight);
    }

    private async void OnImportStamp(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import stamp",
            Filter = StampFilter,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var bytes = await File.ReadAllBytesAsync(dialog.FileName);
            var name = Path.GetFileNameWithoutExtension(dialog.FileName);
            if (string.IsNullOrWhiteSpace(name))
            {
                name = "Stamp";
            }

            _stamp = StampSource.Import(Library(), name, bytes);
            await SwitchToolAsync(SurfaceToolKind.Stamp);
            Fault.Text = string.Empty;
        }
        catch (IOException ex)
        {
            ShowFault(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidDataException ex)
        {
            ShowFault(ex);
        }
        catch (NotSupportedException ex)
        {
            ShowFault(ex);
        }
        catch (FormatException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidOperationException ex)
        {
            ShowFault(ex);
        }
    }

    private async void OnHighlightColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewHighlight(out var color))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(color);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await CommitHighlightAsync(MarkupColorDialog.Read(dialog));
    }

    private async void OnColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewStroke(out var color, out _))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(color);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        var chosen = MarkupColorDialog.Read(dialog);
        if (!TryViewStroke(out _, out var thickness))
        {
            return;
        }

        await CommitStrokeAsync(chosen, thickness);
    }

    private async void OnTextColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewText(out var fontSize, out var color))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(color);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await CommitTextAsync(fontSize, MarkupColorDialog.Read(dialog));
    }

    private async void OnBorderColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewCallout(out _, out var callout))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(callout.Border);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await CommitCalloutAsync(callout.WithBorder(MarkupColorDialog.Read(dialog)));
    }

    private async void OnCalloutTextColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewCallout(out _, out var callout))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(callout.Text);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await CommitCalloutAsync(callout.WithText(MarkupColorDialog.Read(dialog)));
    }

    private async void OnFillColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewCallout(out _, out var callout))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(callout.Fill);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await CommitCalloutAsync(callout.WithFill(MarkupColorDialog.Read(dialog), callout.FillOpacity));
    }

    private async void OnFillOpacity(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewCallout(out _, out var callout))
        {
            return;
        }

        if (!InvariantNumber.TryRead(FillOpacityBox.Text, out var entered) || !SurfaceCallout.IsOpacity(entered))
        {
            ShowProperties();
            return;
        }

        if (entered == callout.FillOpacity)
        {
            return;
        }

        await CommitCalloutAsync(callout.WithFill(callout.Fill, entered));
    }

    private async void OnFontSize(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewText(out var fontSize, out var color))
        {
            return;
        }

        if (!InvariantNumber.TryRead(FontSizeBox.Text, out var entered) || !SurfaceText.IsFontSize(entered))
        {
            ShowProperties();
            return;
        }

        if (entered == fontSize)
        {
            return;
        }

        await CommitTextAsync(entered, color);
    }

    private async void OnThickness(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewStroke(out var color, out var thickness))
        {
            return;
        }

        if (!InvariantNumber.TryRead(ThicknessBox.Text, out var entered) || !SurfaceStroke.IsThickness(entered))
        {
            ShowProperties();
            return;
        }

        if (entered == thickness)
        {
            return;
        }

        await CommitStrokeAsync(color, entered);
    }

    private Task<bool> SwitchToolAsync(SurfaceToolKind kind)
    {
        var run = SwitchAfterAsync(_switching, kind);
        _switching = run;
        return run;
    }

    private async Task<bool> SwitchAfterAsync(Task previous, SurfaceToolKind kind)
    {
        await previous;
        try
        {
            _active = await SurfaceToolDefaults.OpenAsync(_persistence, kind);
            _kind = kind;
            _textMode = false;
            _zoomMode = false;
            ApplyInteraction();
            AttachTool();
            ShowProperties();
            Fault.Text = string.Empty;
            return true;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
            return false;
        }
    }

    private async Task CommitHighlightAsync(Color color)
    {
        try
        {
            if (CurrentPage() is PageSurface page && page.Selected is HighlightMarkup markup)
            {
                page.UpdateHighlight(markup, color);
            }
            else if (_active is not null)
            {
                await _active.SetColorAsync(color);
            }

            ShowProperties();
            Fault.Text = string.Empty;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
            ShowProperties();
        }
    }

    private async Task CommitStrokeAsync(Color color, double thickness)
    {
        try
        {
            if (CurrentPage() is PageSurface page && page.Selected is StrokeMarkup markup)
            {
                page.UpdateStroke(markup, color, thickness);
            }
            else if (_active is not null)
            {
                await _active.SetStrokeAsync(color, thickness);
            }

            ShowProperties();
            Fault.Text = string.Empty;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
            ShowProperties();
        }
    }

    private async Task CommitTextAsync(double fontSize, Color color)
    {
        try
        {
            if (CurrentPage() is PageSurface page && page.Selected is ITextEdit markup)
            {
                page.UpdateText(markup, fontSize, color);
            }
            else if (_active is not null)
            {
                await _active.SetTextAsync(fontSize, color);
            }

            ShowProperties();
            Fault.Text = string.Empty;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
            ShowProperties();
        }
    }

    private async Task CommitCalloutAsync(SurfaceCallout appearance)
    {
        try
        {
            if (CurrentPage() is PageSurface page && page.Selected is PdfViewer.Surface.CalloutMarkup markup)
            {
                page.UpdateCallout(markup, appearance);
            }
            else if (_active is not null)
            {
                await _active.SetCalloutAsync(appearance);
            }

            ShowProperties();
            Fault.Text = string.Empty;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
            ShowProperties();
        }
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        ShowProperties();
    }

    private void AttachTool()
    {
        _primary?.AttachShown();
        _second?.AttachShown();
    }

    private void AttachShown(int page, PageSurface surface)
    {
        if (_active is not SurfaceToolDefaults defaults || _session is not DocumentSession session)
        {
            return;
        }

        if (defaults.Kind == SurfaceToolKind.Highlight)
        {
            _ = AttachHighlightAsync(page, surface, defaults);
            return;
        }

        surface.Attach(CreateTool(surface.Layer, surface.Overlay, defaults, []));
    }

    private async Task AttachHighlightAsync(int page, PageSurface surface, SurfaceToolDefaults defaults)
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        var fragments = await session.FragmentsAsync(page);
        await Dispatcher.InvokeAsync(() =>
        {
            if (_session != session || _active is not SurfaceToolDefaults active || active.Kind != SurfaceToolKind.Highlight)
            {
                return;
            }

            surface.Attach(CreateTool(surface.Layer, surface.Overlay, defaults, fragments));
        }).Task.ConfigureAwait(true);
    }

    private ISurfaceTool CreateTool(MarkupLayer layer, DrawingGroup overlay, SurfaceToolDefaults defaults, IReadOnlyList<PageFragment> fragments)
    {
        if (defaults.Kind is SurfaceToolKind.Select or SurfaceToolKind.Hand)
        {
            return new SurfacePointerTool();
        }

        if (defaults.Kind == SurfaceToolKind.Stamp)
        {
            return new StampTool(layer, _stamp);
        }

        if (defaults.Kind == SurfaceToolKind.Line)
        {
            return new LineTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.TextBox)
        {
            return new TextBoxTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Typewriter)
        {
            return new TypewriterTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Callout)
        {
            return new CalloutTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Highlight)
        {
            return new HighlightTool(layer, overlay, defaults, fragments);
        }

        return new RectangleTool(layer, overlay, defaults);
    }

    private void ShowProperties()
    {
        if (TryViewHighlight(out var highlightColor))
        {
            _refreshing = true;
            StrokeProperties.Visibility = Visibility.Collapsed;
            TextProperties.Visibility = Visibility.Collapsed;
            CalloutProperties.Visibility = Visibility.Collapsed;
            HighlightProperties.Visibility = Visibility.Visible;
            HighlightColorButton.Background = new SolidColorBrush(highlightColor);
            _refreshing = false;
            ShowPropertiesBar();
            return;
        }

        HighlightProperties.Visibility = Visibility.Collapsed;
        if (TryViewCallout(out var calloutSize, out var callout))
        {
            _refreshing = true;
            StrokeProperties.Visibility = Visibility.Collapsed;
            TextProperties.Visibility = Visibility.Visible;
            TextColorProperties.Visibility = Visibility.Collapsed;
            CalloutProperties.Visibility = Visibility.Visible;
            FontSizeBox.Text = InvariantNumber.Text(calloutSize);
            BorderColorButton.Background = new SolidColorBrush(callout.Border);
            CalloutTextButton.Background = new SolidColorBrush(callout.Text);
            FillColorButton.Background = new SolidColorBrush(callout.Fill);
            FillOpacityBox.Text = InvariantNumber.Text(callout.FillOpacity);
            _refreshing = false;
            ShowPropertiesBar();
            return;
        }

        CalloutProperties.Visibility = Visibility.Collapsed;
        TextColorProperties.Visibility = Visibility.Visible;
        if (TryViewText(out var fontSize, out var textColor))
        {
            _refreshing = true;
            StrokeProperties.Visibility = Visibility.Collapsed;
            TextProperties.Visibility = Visibility.Visible;
            TextColorButton.Background = new SolidColorBrush(textColor);
            FontSizeBox.Text = InvariantNumber.Text(fontSize);
            _refreshing = false;
            ShowPropertiesBar();
            return;
        }

        TextProperties.Visibility = Visibility.Collapsed;
        if (!TryViewStroke(out var color, out var thickness))
        {
            StrokeProperties.Visibility = Visibility.Collapsed;
            ShowPropertiesBar();
            return;
        }

        _refreshing = true;
        StrokeProperties.Visibility = Visibility.Visible;
        ColorButton.Background = new SolidColorBrush(color);
        ThicknessBox.Text = InvariantNumber.Text(thickness);
        _refreshing = false;
        ShowPropertiesBar();
    }

    private void ShowPropertiesBar()
    {
        var open = StrokeProperties.Visibility == Visibility.Visible
            || TextProperties.Visibility == Visibility.Visible
            || CalloutProperties.Visibility == Visibility.Visible
            || HighlightProperties.Visibility == Visibility.Visible;
        PropertiesBar.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
    }

    private bool TryViewHighlight(out Color color)
    {
        color = default;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not HighlightMarkup highlight)
            {
                return false;
            }

            color = highlight.Color;
            return true;
        }

        if (_active is not SurfaceToolDefaults defaults || !defaults.ShowsHighlight)
        {
            return false;
        }

        if (CurrentPage() is PageSurface page)
        {
            return page.TryDisplayedHighlight(defaults, out color);
        }

        color = defaults.Color;
        return true;
    }

    private bool TryViewText(out double fontSize, out Color color)
    {
        fontSize = 0;
        color = default;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not ITextEdit text)
            {
                return false;
            }

            fontSize = text.FontSize;
            color = text.Color;
            return true;
        }

        if (_active is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (CurrentPage() is PageSurface page)
        {
            return page.TryDisplayedText(defaults, out fontSize, out color);
        }

        if (!defaults.ShowsText)
        {
            return false;
        }

        fontSize = defaults.FontSize;
        color = defaults.Color;
        return true;
    }

    private bool TryViewCallout(out double fontSize, out SurfaceCallout callout)
    {
        fontSize = 0;
        callout = default;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not PdfViewer.Surface.CalloutMarkup markup)
            {
                return false;
            }

            fontSize = markup.FontSize;
            callout = markup.Appearance;
            return true;
        }

        if (_active is not SurfaceToolDefaults defaults || !defaults.ShowsCallout)
        {
            return false;
        }

        if (CurrentPage() is PageSurface page)
        {
            return page.TryDisplayedCallout(defaults, out fontSize, out callout);
        }

        fontSize = defaults.FontSize;
        callout = defaults.Callout;
        return true;
    }

    private bool TryViewStroke(out Color color, out double thickness)
    {
        color = default;
        thickness = 0;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not StrokeMarkup markup)
            {
                return false;
            }

            color = markup.Color;
            thickness = markup.Thickness;
            return true;
        }

        if (_active is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (CurrentPage() is PageSurface page)
        {
            return page.TryDisplayedStroke(defaults, out color, out thickness);
        }

        if (!defaults.ShowsStroke)
        {
            return false;
        }

        color = defaults.Color;
        thickness = defaults.Thickness;
        return true;
    }

    private StampLibrary Library()
    {
        if (_stamps is null)
        {
            var directory = Path.Combine(Path.GetTempPath(), "csi-surface-stamps-" + Guid.NewGuid().ToString("N"));
            _stamps = new StampLibrary(directory);
        }

        return _stamps;
    }

    private PageSurface? CurrentPage()
    {
        if (_session is DocumentSession session && _pageNumber >= FirstPage && _pageNumber <= session.PageCount)
        {
            return session.Page(_pageNumber);
        }

        return null;
    }

    private IMarkup? SelectedMarkup()
    {
        return CurrentPage()?.Selected;
    }

    private void ApplyInteraction()
    {
        var hand = !_textMode && !_zoomMode && _kind == SurfaceToolKind.Hand;
        var select = !_textMode && !_zoomMode && _kind == SurfaceToolKind.Select;
        _primary?.ApplyTools(hand, select, _textMode, _zoomMode);
        _second?.ApplyTools(hand, select, _textMode, _zoomMode);
        Mark(SelectButton, SurfaceToolKind.Select);
        Mark(HandButton, SurfaceToolKind.Hand);
        Mark(HighlightButton, SurfaceToolKind.Highlight);
        Mark(TextButton, SurfaceToolKind.TextBox);
        Mark(TypewriterButton, SurfaceToolKind.Typewriter);
        Mark(CalloutButton, SurfaceToolKind.Callout);
        Mark(RectangleButton, SurfaceToolKind.Rectangle);
        Mark(LineButton, SurfaceToolKind.Line);
        Mark(StampButton, SurfaceToolKind.Stamp);
        MarkActive(PanButton, hand);
        MarkActive(NavSelectButton, select);
        MarkActive(SelectTextButton, _textMode);
        MarkActive(ZoomToolButton, _zoomMode);
    }

    private void Mark(Button button, SurfaceToolKind kind)
    {
        button.Background = (Brush)FindResource(_kind == kind ? "App.ActiveTool" : "App.ToolBackground");
    }

    private void MarkActive(Button button, bool active)
    {
        button.Background = (Brush)FindResource(active ? "App.ActiveTool" : "App.ToolBackground");
    }

    private void ApplyPageField()
    {
        if (_refreshing || _session is not DocumentSession session || _pageNumber < FirstPage)
        {
            return;
        }

        var text = PageNumberText(PageField.Text);
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var page)
            || page < FirstPage
            || page > session.PageCount)
        {
            PageField.Text = _pageNumber.ToString(CultureInfo.InvariantCulture);
            return;
        }

        if (page == _pageNumber)
        {
            return;
        }

        ShowPage(page);
    }

    private static string PageNumberText(string text)
    {
        var trimmed = text.Trim();
        var slash = trimmed.IndexOf('/');
        return slash < 0 ? trimmed : trimmed[..slash].Trim();
    }

    private void FillNavigation()
    {
        _refreshing = true;
        PageList.ItemsSource = null;
        BookmarkTree.Items.Clear();
        if (_session is DocumentSession session)
        {
            var pages = new int[session.PageCount];
            for (var number = FirstPage; number <= session.PageCount; number++)
            {
                pages[number - FirstPage] = number;
            }

            PageList.ItemsSource = pages;
            foreach (var bookmark in session.Bookmarks)
            {
                BookmarkTree.Items.Add(CreateBookmark(bookmark));
            }
        }

        _refreshing = false;
        QueueThumbs();
    }

    private void OnPageContainers(object? sender, EventArgs e)
    {
        QueueThumbs();
    }

    private void OnPageListScroll(object sender, ScrollChangedEventArgs e)
    {
        QueueThumbs();
    }

    private void OnPageListLayout(object? sender, EventArgs e)
    {
        QueueThumbs();
    }

    private void QueueThumbs()
    {
        if (_thumbQueued || _session is null)
        {
            return;
        }

        _thumbQueued = true;
        Dispatcher.BeginInvoke(() => { _ = DrawNextThumbAsync(); }, DispatcherPriority.Background);
    }

    private async Task DrawNextThumbAsync()
    {
        _thumbQueued = false;
        if (_session is not DocumentSession session)
        {
            return;
        }

        var item = NextVisibleThumb();
        if (item is null)
        {
            return;
        }

        var page = PageList.ItemContainerGenerator.IndexFromContainer(item) + FirstPage;
        if (page < FirstPage)
        {
            QueueThumbs();
            return;
        }

        var width = (double)FindResource("App.ThumbWidth");
        var height = (double)FindResource("App.ThumbHeight");
        var thumbnail = await session.ThumbnailAsync(page, width, height);
        await Dispatcher.InvokeAsync(() =>
        {
            if (_session != session || thumbnail is null)
            {
                QueueThumbs();
                return;
            }

            item.Tag = page;
            item.Content = CreateThumb(page, thumbnail);
            QueueThumbs();
        }).Task.ConfigureAwait(true);
    }

    private ListBoxItem? NextVisibleThumb()
    {
        if (ItemsPanel(PageList) is not Panel panel)
        {
            return null;
        }

        var count = VisualTreeHelper.GetChildrenCount(panel);
        for (var index = 0; index < count; index++)
        {
            if (VisualTreeHelper.GetChild(panel, index) is not ListBoxItem item)
            {
                continue;
            }

            if (!RowOnScreen(item))
            {
                continue;
            }

            var page = PageList.ItemContainerGenerator.IndexFromContainer(item) + FirstPage;
            if (page < FirstPage)
            {
                continue;
            }

            if (item.Tag is int tagged && tagged == page && item.Content is StackPanel)
            {
                continue;
            }

            return item;
        }

        return null;
    }

    private bool RowOnScreen(ListBoxItem item)
    {
        if (!item.IsVisible || item.RenderSize.Width <= 0 || item.RenderSize.Height <= 0)
        {
            return false;
        }

        if (FindViewer(PageList) is not ScrollViewer viewer || viewer.ActualHeight <= 0)
        {
            return false;
        }

        if (!Under(item, viewer))
        {
            return false;
        }

        var bounds = item.TransformToAncestor(viewer).TransformBounds(new Rect(item.RenderSize));
        var viewport = new Rect(0, 0, viewer.ActualWidth, viewer.ActualHeight);
        return bounds.IntersectsWith(viewport);
    }

    private static Panel? ItemsPanel(DependencyObject root)
    {
        if (root is VirtualizingPanel panel)
        {
            return panel;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = ItemsPanel(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static ScrollViewer? FindViewer(DependencyObject root)
    {
        if (root is ScrollViewer viewer)
        {
            return viewer;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FindViewer(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static bool Under(DependencyObject node, DependencyObject ancestor)
    {
        for (var current = node; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current == ancestor)
            {
                return true;
            }
        }

        return false;
    }

    private StackPanel CreateThumb(int page, ImageSource thumbnail)
    {
        var plate = new System.Windows.Shapes.Rectangle
        {
            Fill = new ImageBrush(thumbnail)
            {
                Stretch = Stretch.Uniform
            },
            Style = (Style)FindResource("ThumbPlate")
        };
        var caption = new TextBlock
        {
            Text = page.ToString(CultureInfo.InvariantCulture),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = (Thickness)FindResource("App.ThumbCaptionMargin")
        };
        var frame = new Border
        {
            Child = plate,
            Background = (Brush)FindResource("App.ChromeBackground"),
            BorderBrush = (Brush)FindResource("App.Border"),
            BorderThickness = (Thickness)FindResource("App.SwatchBorder"),
            Margin = (Thickness)FindResource("App.BarPadding"),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var stack = new StackPanel();
        stack.Children.Add(frame);
        stack.Children.Add(caption);
        return stack;
    }

    private TreeViewItem CreateBookmark(PdfBookmark bookmark)
    {
        var item = new TreeViewItem
        {
            Header = bookmark.Title,
            Tag = bookmark.Page,
            IsExpanded = true
        };
        foreach (var child in bookmark.Children)
        {
            item.Items.Add(CreateBookmark(child));
        }

        return item;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is TextBox)
        {
            return;
        }

        if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
        {
            var text = _focus?.SelectedText() ?? string.Empty;
            if (text.Length == 0)
            {
                return;
            }

            try
            {
                Clipboard.SetText(text);
                e.Handled = true;
            }
            catch (ExternalException ex)
            {
                Fault.Text = ex.Message;
            }

            return;
        }

        if (e.Key == Key.Space)
        {
            if (_focus?.IsEditing == true)
            {
                return;
            }

            _primary?.SetSpace(true);
            _second?.SetSpace(true);
            e.Handled = true;
            return;
        }

        if (_focus?.IsEditing == true)
        {
            return;
        }

        if (e.Key == Key.Delete)
        {
            if (CurrentPage() is PageSurface page && page.DeleteSelected())
            {
                e.Handled = true;
            }

            return;
        }

        if (e.Key is Key.PageDown or Key.Right)
        {
            ShowPage(_pageNumber + 1);
            e.Handled = true;
            return;
        }

        if (e.Key is Key.PageUp or Key.Left)
        {
            ShowPage(_pageNumber - 1);
            e.Handled = true;
        }
    }

    private void OnPreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space)
        {
            return;
        }

        _primary?.SetSpace(false);
        _second?.SetSpace(false);
        e.Handled = true;
    }

    private async void OnClosed(object? sender, EventArgs e)
    {
        Closed -= OnClosed;
        PageList.ItemContainerGenerator.StatusChanged -= OnPageContainers;
        PageList.RemoveHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnPageListScroll));
        PageList.LayoutUpdated -= OnPageListLayout;
        if (_primary is not null)
        {
            _primary.Activated -= OnPaneActivated;
            _primary.PageChanged -= OnPaneChanged;
            _primary.SelectionChanged -= OnSelectionChanged;
        }

        CloseSplit();
        var bounds = WindowBounds.Read(this);
        _session?.Dispose();
        _session = null;
        _placementSaved = WindowPlacementSave.SaveAsync(_persistence, _placement, bounds, Report);
        await _placementSaved;
    }

    private void ShowFault(Exception exception)
    {
        Fault.Text = exception.Message;
    }
}
