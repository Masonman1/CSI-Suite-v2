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
    private readonly StampLibrary _stamps;
    private DocumentSession? _session;
    private SurfaceToolDefaults? _active;
    private StampSource? _stamp;
    private DocumentPane? _primary;
    private DocumentPane? _second;
    private DocumentPane? _focus;
    private SurfaceToolKind _kind = SurfaceToolKind.Rectangle;
    private Task _switching = Task.CompletedTask;
    private Task _persisting = Task.CompletedTask;
    private Task _placementSaved = Task.CompletedTask;
    private string? _afterTools;
    private int _pageNumber;
    private bool _refreshing;
    private bool _textMode;
    private bool _zoomMode;
    private bool _idle;
    private bool _exiting;
    private bool _keepBox;

    internal Task PlacementSaved => _placementSaved;

    internal DocumentSession? Session => _session;

    public SurfaceHostWindow(UIPersistence persistence, WindowPlacement placement, StampLibrary stamps)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(placement);
        ArgumentNullException.ThrowIfNull(stamps);
        _persistence = persistence;
        _placement = placement;
        _stamps = stamps;
        InitializeComponent();
        WindowBounds.Apply(this, placement);
        _primary = new DocumentPane(PrimaryPane, PageView);
        _primary.Attach = AttachShown;
        _primary.Activated += OnPaneActivated;
        _primary.PageChanged += OnPaneChanged;
        _primary.SelectionChanged += OnSelectionChanged;
        _primary.DrawCaptureLost += OnDrawCaptureLost;
        _primary.EditorEscape += OnEditorEscape;
        _focus = _primary;
        PreviewKeyDown += OnPreviewKeyDown;
        PreviewKeyUp += OnPreviewKeyUp;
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
        try
        {
            _stamps.Load();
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
        ExitToIdle();
        ShowPage(FirstPage);
    }

    private void OnPreviousPage(object sender, RoutedEventArgs e)
    {
        ExitToIdle();
        ShowPage(_pageNumber - 1);
    }

    private void OnNextPage(object sender, RoutedEventArgs e)
    {
        ExitToIdle();
        ShowPage(_pageNumber + 1);
    }

    private void OnLastPage(object sender, RoutedEventArgs e)
    {
        ExitToIdle();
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

        ExitToIdle();
        ApplyPageField();
        e.Handled = true;
    }

    private void OnPageField(object sender, RoutedEventArgs e)
    {
        ExitToIdle();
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

        ExitToIdle();
        pane.Restore(session, state);
        _focus.FocusPage();
    }

    private void OnNextView(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session || _focus is not DocumentPane pane || !pane.History.TryNext(out var state))
        {
            return;
        }

        ExitToIdle();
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

        ExitToIdle();
        ShowPage(page);
    }

    private void OnBookmarkSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (_refreshing || e.NewValue is not TreeViewItem item || item.Tag is not int page)
        {
            return;
        }

        ExitToIdle();
        ShowPage(page);
    }

    private void ShowPage(int page)
    {
        if (_session is not DocumentSession session || page < FirstPage || page > session.PageCount || page == _pageNumber)
        {
            return;
        }

        if (_pageNumber >= FirstPage)
        {
            ExitToIdle();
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
        if (sender is not DocumentPane pane)
        {
            return;
        }

        if (_primary != pane)
        {
            _primary?.CommitOpenEditor();
        }

        if (_second != pane)
        {
            _second?.CommitOpenEditor();
        }

        if (pane == _focus)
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
        var root = new Grid();
        root.Children.Add(page);
        var pane = new DocumentPane(root, page);
        pane.Attach = AttachShown;
        pane.Activated += OnPaneActivated;
        pane.PageChanged += OnPaneChanged;
        pane.SelectionChanged += OnSelectionChanged;
        pane.DrawCaptureLost += OnDrawCaptureLost;
        pane.EditorEscape += OnEditorEscape;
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
        _second.DrawCaptureLost -= OnDrawCaptureLost;
        _second.EditorEscape -= OnEditorEscape;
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

    private async void OnArrow(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Arrow);
    }

    private async void OnCloud(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Cloud);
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

    private void OnStamp(object sender, RoutedEventArgs e)
    {
        try
        {
            StampPicker.Open(StampButton, _stamps.Load(), OnChooseStamp, OnImportStamp);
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
    }

    private async void OnHighlight(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Highlight);
    }

    private async void OnStrikeThrough(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.StrikeThrough);
    }

    private async void OnChooseStamp(StampEntry entry)
    {
        try
        {
            _stamp = StampSource.From(entry);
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

    private async void OnImportStamp()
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
            await ImportStampFileAsync(dialog.FileName);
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

    internal async Task ImportStampFileAsync(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        var bytes = await File.ReadAllBytesAsync(path);
        var name = Path.GetFileNameWithoutExtension(path);
        if (string.IsNullOrWhiteSpace(name))
        {
            name = "Stamp";
        }

        _stamp = StampSource.Import(_stamps, name, bytes);
        await SwitchToolAsync(SurfaceToolKind.Stamp);
        Fault.Text = string.Empty;
    }

    private async void OnHighlightColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewHighlight(out var color, out _))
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
        if (_refreshing || !TryViewFill(out var fill, out var opacity))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(fill);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await CommitFillAsync(MarkupColorDialog.Read(dialog), opacity);
    }

    private async void OnFillOpacity(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewFill(out var fill, out var opacity))
        {
            return;
        }

        if (!InvariantNumber.TryRead(FillOpacityBox.Text, out var entered) || !SurfaceCallout.IsOpacity(entered))
        {
            ShowProperties();
            return;
        }

        if (entered == opacity)
        {
            return;
        }

        await CommitFillAsync(fill, entered);
    }

    private async void OnScallop(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewScallop(out var scallop))
        {
            return;
        }

        if (!InvariantNumber.TryRead(ScallopBox.Text, out var entered) || !SurfaceStroke.IsScallop(entered))
        {
            ShowProperties();
            return;
        }

        if (entered == scallop)
        {
            return;
        }

        await CommitScallopAsync(entered);
    }

    private async void OnBorderThickness(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewBorderThickness(out var thickness))
        {
            return;
        }

        if (!InvariantNumber.TryRead(BorderThicknessBox.Text, out var entered) || !SurfaceStroke.IsThickness(entered))
        {
            ShowProperties();
            return;
        }

        if (entered == thickness)
        {
            return;
        }

        await CommitBorderThicknessAsync(entered);
    }

    private async void OnHighlightOpacity(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewHighlight(out _, out var opacity))
        {
            return;
        }

        if (!InvariantNumber.TryRead(HighlightOpacityBox.Text, out var entered) || !SurfaceHighlightDefaults.IsOpacity(entered))
        {
            ShowProperties();
            return;
        }

        if (entered == opacity)
        {
            return;
        }

        await CommitHighlightOpacityAsync(entered);
    }

    private async void OnBold(object sender, RoutedEventArgs e)
    {
        await CommitTextStyleAsync();
    }

    private async void OnItalic(object sender, RoutedEventArgs e)
    {
        await CommitTextStyleAsync();
    }

    private async void OnUnderline(object sender, RoutedEventArgs e)
    {
        await CommitTextStyleAsync();
    }

    private async void OnAlignment(object sender, SelectionChangedEventArgs e)
    {
        if (e.RemovedItems.Count == 0)
        {
            return;
        }

        await CommitTextStyleAsync();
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
        var run = SwitchAfterAsync(_switching, _persisting, kind);
        _switching = run;
        return run;
    }

    private async Task<bool> SwitchAfterAsync(Task previous, Task persisting, SurfaceToolKind kind)
    {
        await previous;
        await persisting;
        try
        {
            ExitToIdle();
            _active = await SurfaceToolDefaults.OpenAsync(_persistence, kind);
            _kind = kind;
            _idle = false;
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

    private Task CommitHighlightAsync(Color color)
    {
        return PersistAsync(async () =>
        {
            if (CurrentPage() is PageSurface page && page.Selected is HighlightMarkup markup)
            {
                page.UpdateHighlight(markup, color);
            }
            else if (_active is not null)
            {
                await _active.SetColorAsync(color);
            }
        });
    }

    private Task CommitHighlightOpacityAsync(double opacity)
    {
        return PersistAsync(async () =>
        {
            if (CurrentPage() is PageSurface page && page.Selected is HighlightMarkup markup)
            {
                page.UpdateHighlightOpacity(markup, opacity);
            }
            else if (_active is not null)
            {
                await _active.SetHighlightOpacityAsync(opacity);
            }
        });
    }

    private Task CommitFillAsync(Color fill, double opacity)
    {
        return PersistAsync(async () =>
        {
            if (CurrentPage() is PageSurface page && page.Selected is IMarkup selected)
            {
                if (selected is PdfViewer.Surface.CalloutMarkup callout)
                {
                    page.UpdateCallout(callout, callout.Appearance.WithFill(fill, opacity));
                }
                else if (selected is TextBoxMarkup box)
                {
                    page.UpdateFill(box, fill, opacity);
                }
                else if (selected is RectangleMarkup or CloudMarkup)
                {
                    page.UpdateFill((StrokeMarkup)selected, fill, opacity);
                }
            }
            else if (_active is not null)
            {
                if (_active.ShowsCallout)
                {
                    await _active.SetCalloutAsync(_active.Callout.WithFill(fill, opacity));
                }
                else
                {
                    await _active.SetFillAsync(fill, opacity);
                }
            }
        });
    }

    private Task CommitScallopAsync(double scallop)
    {
        return PersistAsync(async () =>
        {
            if (CurrentPage() is PageSurface page && page.Selected is CloudMarkup markup)
            {
                page.UpdateScallop(markup, scallop);
            }
            else if (_active is not null)
            {
                await _active.SetScallopAsync(scallop);
            }
        });
    }

    private Task CommitBorderThicknessAsync(double thickness)
    {
        return PersistAsync(async () =>
        {
            if (CurrentPage() is PageSurface page && page.Selected is IMarkup selected)
            {
                if (selected is PdfViewer.Surface.CalloutMarkup callout)
                {
                    page.UpdateCallout(callout, callout.Appearance.WithThickness(thickness));
                }
                else if (selected is TextBoxMarkup box)
                {
                    page.UpdateTextBoxThickness(box, thickness);
                }
            }
            else if (_active is not null)
            {
                if (_active.ShowsCallout)
                {
                    await _active.SetCalloutAsync(_active.Callout.WithThickness(thickness));
                }
                else
                {
                    await _active.SetTextThicknessAsync(thickness);
                }
            }
        });
    }

    private async Task CommitTextStyleAsync()
    {
        if (_refreshing || !TryViewTextStyle(out var bold, out var italic, out var underline, out var horizontal, out var vertical))
        {
            return;
        }

        var nextBold = BoldButton.IsChecked == true;
        var nextItalic = ItalicButton.IsChecked == true;
        var nextUnderline = UnderlineButton.IsChecked == true;
        if (!TryReadAlignment(HorizontalAlignmentBox, out HorizontalAlignment nextHorizontal))
        {
            nextHorizontal = horizontal;
        }

        if (!TryReadAlignment(VerticalAlignmentBox, out VerticalAlignment nextVertical))
        {
            nextVertical = vertical;
        }

        if (nextBold == bold
            && nextItalic == italic
            && nextUnderline == underline
            && nextHorizontal == horizontal
            && nextVertical == vertical)
        {
            return;
        }

        await PersistAsync(async () =>
        {
            if (CurrentPage() is PageSurface page && page.Selected is ITextEdit markup)
            {
                page.UpdateTextStyle(markup, nextBold, nextItalic, nextUnderline, nextHorizontal, nextVertical);
            }
            else if (_active is not null)
            {
                await _active.SetTextStyleAsync(nextBold, nextItalic, nextUnderline, nextHorizontal, nextVertical);
            }
        });
    }

    private Task PersistAsync(Func<Task> work)
    {
        var run = PersistAfterAsync(_persisting, _switching, work);
        _persisting = run;
        return run;
    }

    private async Task PersistAfterAsync(Task previous, Task switching, Func<Task> work)
    {
        await previous;
        await switching;
        try
        {
            await work();
            ShowProperties();
            Fault.Text = string.Empty;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
            ShowProperties();
        }
    }

    private Task CommitStrokeAsync(Color color, double thickness)
    {
        return PersistAsync(async () =>
        {
            if (CurrentPage() is PageSurface page && page.Selected is StrokeMarkup markup)
            {
                page.UpdateStroke(markup, color, thickness);
            }
            else if (_active is not null)
            {
                await _active.SetStrokeAsync(color, thickness);
            }
        });
    }

    private Task CommitTextAsync(double fontSize, Color color)
    {
        return PersistAsync(async () =>
        {
            if (CurrentPage() is PageSurface page && page.Selected is ITextEdit markup)
            {
                page.UpdateText(markup, fontSize, color);
            }
            else if (_active is not null)
            {
                await _active.SetTextAsync(fontSize, color);
            }
        });
    }

    private Task CommitCalloutAsync(SurfaceCallout appearance)
    {
        return PersistAsync(async () =>
        {
            if (CurrentPage() is PageSurface page && page.Selected is PdfViewer.Surface.CalloutMarkup markup)
            {
                page.UpdateCallout(markup, appearance);
            }
            else if (_active is not null)
            {
                await _active.SetCalloutAsync(appearance);
            }
        });
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        if (KeepsCommittedStroke() || KeepsCommittedBox() || KeepsCommittedStamp() || KeepsCommittedBand())
        {
            ExitToIdle();
        }
        else if (_idle && SelectedMarkup() is null)
        {
            ExitToIdle();
        }

        ShowProperties();
    }

    private void OnDrawCaptureLost(object? sender, EventArgs e)
    {
        ExitToIdle();
    }

    private void OnEditorEscape(object? sender, EventArgs e)
    {
        _keepBox = true;
        try
        {
            ExitToIdle();
        }
        finally
        {
            _keepBox = false;
        }
    }

    private void ExitToIdle()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        try
        {
            var keepSelection = KeepsCommittedMarkup();
            CommitOpenEditor();
            CancelActiveTool();
            StopActiveTool();
            if (!keepSelection)
            {
                ClearSelection();
            }

            _idle = true;
            _active = null;
            ApplyInteraction();
            ShowProperties();
        }
        finally
        {
            _exiting = false;
        }
    }

    private bool CancelPendingStroke()
    {
        if (!StrokeToolActive())
        {
            return false;
        }

        return CurrentPage() is PageSurface page && page.Cancel();
    }

    private bool StrokeToolActive()
    {
        return !_idle && (_kind == SurfaceToolKind.Line
            || _kind == SurfaceToolKind.Arrow
            || _kind == SurfaceToolKind.Rectangle
            || _kind == SurfaceToolKind.Cloud);
    }

    private bool KeepsCommittedStroke()
    {
        if (_idle)
        {
            return false;
        }

        if (_kind == SurfaceToolKind.Line)
        {
            return SelectedMarkup() is LineMarkup;
        }

        if (_kind == SurfaceToolKind.Arrow)
        {
            return SelectedMarkup() is ArrowMarkup;
        }

        if (_kind == SurfaceToolKind.Cloud)
        {
            return SelectedMarkup() is CloudMarkup;
        }

        return _kind == SurfaceToolKind.Rectangle && SelectedMarkup() is RectangleMarkup;
    }

    private bool KeepsCommittedMarkup()
    {
        if (KeepsCommittedStroke())
        {
            return true;
        }

        if (!_idle
            && _kind == SurfaceToolKind.Typewriter
            && SelectedMarkup() is TypewriterMarkup markup
            && CurrentPage() is PageSurface page
            && page.Layer.Items.Contains(markup))
        {
            return true;
        }

        if (KeepsCommittedBox())
        {
            return true;
        }

        if (KeepsCommittedStamp())
        {
            return true;
        }

        return _keepBox
            && SelectedMarkup() is IMarkup kept
            && IsBoxedMarkup(kept)
            && CurrentPage() is PageSurface textPage
            && textPage.Layer.Items.Contains(kept);
    }

    private bool KeepsCommittedBox()
    {
        if (_idle || CurrentPage() is not PageSurface page || SelectedMarkup() is not IMarkup markup)
        {
            return false;
        }

        if (!page.Layer.Items.Contains(markup))
        {
            return false;
        }

        return (_kind == SurfaceToolKind.TextBox && markup is TextBoxMarkup)
            || (_kind == SurfaceToolKind.Callout && markup is PdfViewer.Surface.CalloutMarkup);
    }

    private bool KeepsCommittedStamp()
    {
        if (_idle || _kind != SurfaceToolKind.Stamp || CurrentPage() is not PageSurface page)
        {
            return false;
        }

        return SelectedMarkup() is Surface.StampMarkup markup && page.Layer.Items.Contains(markup);
    }

    private bool KeepsCommittedBand()
    {
        if (_idle)
        {
            return false;
        }

        if (_kind == SurfaceToolKind.Highlight)
        {
            return SelectedMarkup() is HighlightMarkup;
        }

        return _kind == SurfaceToolKind.StrikeThrough && SelectedMarkup() is StrikeThroughMarkup;
    }

    private static bool IsBoxedMarkup(IMarkup? markup)
    {
        return markup is TextBoxMarkup or PdfViewer.Surface.CalloutMarkup;
    }

    private void CommitOpenEditor()
    {
        _primary?.CommitOpenEditor();
        _second?.CommitOpenEditor();
    }

    private void CancelActiveTool()
    {
        EachShown(page => page.Cancel());
    }

    private void StopActiveTool()
    {
        EachShown(page => page.Stop());
    }

    private void ClearSelection()
    {
        EachShown(page => page.ClearSelection());
    }

    private void EachShown(Action<PageSurface> action)
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        if (_primary is DocumentPane primary && primary.Number >= FirstPage)
        {
            action(session.Page(primary.Number));
        }

        if (_second is DocumentPane second && second.Number >= FirstPage)
        {
            action(session.Page(second.Number));
        }
    }

    private void AttachTool()
    {
        _primary?.AttachShown();
        _second?.AttachShown();
    }

    private void AttachShown(int page, PageSurface surface)
    {
        if (_idle || _active is not SurfaceToolDefaults defaults || _session is not DocumentSession session)
        {
            surface.Stop();
            return;
        }

        if (UsesBands(defaults.Kind))
        {
            _ = AttachBandAsync(page, surface, defaults);
            return;
        }

        surface.Attach(CreateTool(surface, defaults, []));
    }

    private async Task AttachBandAsync(int page, PageSurface surface, SurfaceToolDefaults defaults)
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        var fragments = await session.FragmentsAsync(page);
        await Dispatcher.InvokeAsync(() =>
        {
            if (_session != session || _active is not SurfaceToolDefaults active || active.Kind != defaults.Kind)
            {
                return;
            }

            surface.Attach(CreateTool(surface, defaults, fragments));
            ShowBandFragments(page, fragments);
        }).Task.ConfigureAwait(true);
    }

    private void ShowBandFragments(int page, IReadOnlyList<PageFragment> fragments)
    {
        if (_primary is DocumentPane primary && primary.Number == page)
        {
            primary.Page.SetFragments(fragments);
        }

        if (_second is DocumentPane second && second.Number == page)
        {
            second.Page.SetFragments(fragments);
        }
    }

    private ISurfaceTool CreateTool(PageSurface surface, SurfaceToolDefaults defaults, IReadOnlyList<PageFragment> fragments)
    {
        var layer = surface.Layer;
        var overlay = surface.Overlay;
        if (defaults.Kind is SurfaceToolKind.Select or SurfaceToolKind.Hand)
        {
            return new SurfacePointerTool();
        }

        if (defaults.Kind == SurfaceToolKind.Stamp)
        {
            return new StampTool(layer, overlay, _stamp);
        }

        if (defaults.Kind == SurfaceToolKind.Line)
        {
            return new LineTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Arrow)
        {
            return new ArrowTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Cloud)
        {
            return new CloudTool(layer, overlay, defaults);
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

        if (defaults.Kind == SurfaceToolKind.StrikeThrough)
        {
            return new StrikeThroughTool(layer, overlay, defaults, fragments);
        }

        return new RectangleTool(layer, overlay, defaults);
    }

    private static bool UsesBands(SurfaceToolKind kind)
    {
        return kind is SurfaceToolKind.Highlight or SurfaceToolKind.StrikeThrough;
    }

    private void ShowProperties()
    {
        _refreshing = true;
        try
        {
            HidePropertyPanels();
            if (TryViewHighlight(out var highlightColor, out var highlightOpacity))
            {
                HighlightProperties.Visibility = Visibility.Visible;
                HighlightColorButton.Background = new SolidColorBrush(highlightColor);
                HighlightOpacityBox.Text = InvariantNumber.Text(highlightOpacity);
                return;
            }

            if (TryViewCallout(out var calloutSize, out var callout))
            {
                TextProperties.Visibility = Visibility.Visible;
                TextColorProperties.Visibility = Visibility.Collapsed;
                CalloutProperties.Visibility = Visibility.Visible;
                FillProperties.Visibility = Visibility.Visible;
                BorderThicknessProperties.Visibility = Visibility.Visible;
                TextStyleProperties.Visibility = Visibility.Visible;
                FontSizeBox.Text = InvariantNumber.Text(calloutSize);
                BorderColorButton.Background = new SolidColorBrush(callout.Border);
                CalloutTextButton.Background = new SolidColorBrush(callout.Text);
                FillColorButton.Background = new SolidColorBrush(callout.Fill);
                FillOpacityBox.Text = InvariantNumber.Text(callout.FillOpacity);
                BorderThicknessBox.Text = InvariantNumber.Text(callout.Thickness);
                ShowTextStyle();
                return;
            }

            TextColorProperties.Visibility = Visibility.Visible;
            if (TryViewText(out var fontSize, out var textColor))
            {
                TextProperties.Visibility = Visibility.Visible;
                TextColorButton.Background = new SolidColorBrush(textColor);
                FontSizeBox.Text = InvariantNumber.Text(fontSize);
                TextStyleProperties.Visibility = Visibility.Visible;
                ShowTextStyle();
                if (TryViewFill(out var textFill, out var textFillOpacity))
                {
                    FillProperties.Visibility = Visibility.Visible;
                    FillColorButton.Background = new SolidColorBrush(textFill);
                    FillOpacityBox.Text = InvariantNumber.Text(textFillOpacity);
                }

                if (TryViewBorderThickness(out var textThickness))
                {
                    BorderThicknessProperties.Visibility = Visibility.Visible;
                    BorderThicknessBox.Text = InvariantNumber.Text(textThickness);
                }

                return;
            }

            if (!TryViewStroke(out var color, out var thickness))
            {
                return;
            }

            StrokeProperties.Visibility = Visibility.Visible;
            ColorButton.Background = new SolidColorBrush(color);
            ThicknessBox.Text = InvariantNumber.Text(thickness);
            if (TryViewFill(out var fill, out var fillOpacity))
            {
                FillProperties.Visibility = Visibility.Visible;
                FillColorButton.Background = new SolidColorBrush(fill);
                FillOpacityBox.Text = InvariantNumber.Text(fillOpacity);
            }

            if (TryViewScallop(out var scallop))
            {
                ScallopProperties.Visibility = Visibility.Visible;
                ScallopBox.Text = InvariantNumber.Text(scallop);
            }
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void HidePropertyPanels()
    {
        StrokeProperties.Visibility = Visibility.Collapsed;
        HighlightProperties.Visibility = Visibility.Collapsed;
        TextProperties.Visibility = Visibility.Collapsed;
        CalloutProperties.Visibility = Visibility.Collapsed;
        FillProperties.Visibility = Visibility.Collapsed;
        ScallopProperties.Visibility = Visibility.Collapsed;
        BorderThicknessProperties.Visibility = Visibility.Collapsed;
        TextStyleProperties.Visibility = Visibility.Collapsed;
        TextColorProperties.Visibility = Visibility.Visible;
    }

    private void ShowTextStyle()
    {
        if (!TryViewTextStyle(out var bold, out var italic, out var underline, out var horizontal, out var vertical))
        {
            return;
        }

        BoldButton.IsChecked = bold;
        ItalicButton.IsChecked = italic;
        UnderlineButton.IsChecked = underline;
        SelectAlignment(HorizontalAlignmentBox, horizontal.ToString());
        SelectAlignment(VerticalAlignmentBox, vertical.ToString());
    }

    private static void SelectAlignment(ComboBox box, string value)
    {
        foreach (var item in box.Items)
        {
            if (item is ComboBoxItem choice && Equals(choice.Content, value))
            {
                box.SelectedItem = choice;
                return;
            }
        }
    }

    private static bool TryReadAlignment<T>(ComboBox box, out T alignment)
        where T : struct
    {
        alignment = default;
        if (box.SelectedItem is not ComboBoxItem choice || choice.Content is not string text)
        {
            return false;
        }

        return Enum.TryParse(text, ignoreCase: true, out alignment);
    }

    private bool TryViewHighlight(out Color color, out double opacity)
    {
        color = default;
        opacity = 0;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not HighlightMarkup highlight)
            {
                return false;
            }

            color = highlight.Color;
            opacity = highlight.Opacity;
            return true;
        }

        if (_active is not SurfaceToolDefaults defaults || !defaults.ShowsHighlight)
        {
            return false;
        }

        if (CurrentPage() is PageSurface page)
        {
            return page.TryDisplayedHighlight(defaults, out color, out opacity);
        }

        color = defaults.Color;
        opacity = defaults.HighlightOpacity;
        return true;
    }

    private bool TryViewFill(out Color fill, out double opacity)
    {
        fill = default;
        opacity = 0;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is RectangleMarkup or CloudMarkup)
            {
                var stroke = (StrokeMarkup)selected;
                fill = stroke.Fill;
                opacity = stroke.FillOpacity;
                return true;
            }

            if (selected is TextBoxMarkup box)
            {
                fill = box.Fill;
                opacity = box.FillOpacity;
                return true;
            }

            if (selected is PdfViewer.Surface.CalloutMarkup callout)
            {
                fill = callout.FillColor;
                opacity = callout.FillOpacity;
                return true;
            }

            return false;
        }

        if (_active is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (defaults.Kind is SurfaceToolKind.Rectangle or SurfaceToolKind.Cloud)
        {
            fill = defaults.Stroke.Fill;
            opacity = defaults.Stroke.FillOpacity;
            return true;
        }

        if (defaults.Kind == SurfaceToolKind.TextBox)
        {
            fill = defaults.Text.Fill;
            opacity = defaults.Text.FillOpacity;
            return true;
        }

        if (defaults.ShowsCallout)
        {
            fill = defaults.Callout.Fill;
            opacity = defaults.Callout.FillOpacity;
            return true;
        }

        return false;
    }

    private bool TryViewScallop(out double scallop)
    {
        scallop = 0;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not CloudMarkup cloud)
            {
                return false;
            }

            scallop = cloud.Scallop;
            return true;
        }

        if (_active is not SurfaceToolDefaults defaults || defaults.Kind != SurfaceToolKind.Cloud)
        {
            return false;
        }

        scallop = defaults.Stroke.Scallop;
        return true;
    }

    private bool TryViewBorderThickness(out double thickness)
    {
        thickness = 0;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is TextBoxMarkup box)
            {
                thickness = box.Thickness;
                return true;
            }

            if (selected is PdfViewer.Surface.CalloutMarkup callout)
            {
                thickness = callout.Thickness;
                return true;
            }

            return false;
        }

        if (_active is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (defaults.Kind == SurfaceToolKind.TextBox)
        {
            thickness = defaults.Text.Thickness;
            return true;
        }

        if (defaults.ShowsCallout)
        {
            thickness = defaults.Callout.Thickness;
            return true;
        }

        return false;
    }

    private bool TryViewTextStyle(
        out bool bold,
        out bool italic,
        out bool underline,
        out HorizontalAlignment horizontal,
        out VerticalAlignment vertical)
    {
        bold = false;
        italic = false;
        underline = false;
        horizontal = SurfaceText.FallbackHorizontalAlignment;
        vertical = SurfaceText.FallbackVerticalAlignment;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is TextBoxMarkup box)
            {
                bold = box.Bold;
                italic = box.Italic;
                underline = box.Underline;
                horizontal = box.HorizontalAlignment;
                vertical = box.VerticalAlignment;
                return true;
            }

            if (selected is TypewriterMarkup typewriter)
            {
                bold = typewriter.Content.Bold;
                italic = typewriter.Content.Italic;
                underline = typewriter.Content.Underline;
                horizontal = typewriter.Content.HorizontalAlignment;
                vertical = typewriter.Content.VerticalAlignment;
                return true;
            }

            if (selected is PdfViewer.Surface.CalloutMarkup callout)
            {
                bold = callout.Content.Bold;
                italic = callout.Content.Italic;
                underline = callout.Content.Underline;
                horizontal = callout.Content.HorizontalAlignment;
                vertical = callout.Content.VerticalAlignment;
                return true;
            }

            return false;
        }

        if (_active is not SurfaceToolDefaults defaults || !defaults.ShowsText)
        {
            return false;
        }

        bold = defaults.Text.Bold;
        italic = defaults.Text.Italic;
        underline = defaults.Text.Underline;
        horizontal = defaults.Text.HorizontalAlignment;
        vertical = defaults.Text.VerticalAlignment;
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
        var hand = !_idle && !_textMode && !_zoomMode && _kind == SurfaceToolKind.Hand;
        var select = !_idle && !_textMode && !_zoomMode && _kind == SurfaceToolKind.Select;
        _primary?.ApplyTools(hand, select, _textMode, _zoomMode);
        _second?.ApplyTools(hand, select, _textMode, _zoomMode);
        Mark(SelectButton, SurfaceToolKind.Select);
        Mark(HandButton, SurfaceToolKind.Hand);
        Mark(HighlightButton, SurfaceToolKind.Highlight);
        Mark(StrikeThroughButton, SurfaceToolKind.StrikeThrough);
        Mark(TextButton, SurfaceToolKind.TextBox);
        Mark(TypewriterButton, SurfaceToolKind.Typewriter);
        Mark(CalloutButton, SurfaceToolKind.Callout);
        Mark(RectangleButton, SurfaceToolKind.Rectangle);
        Mark(LineButton, SurfaceToolKind.Line);
        Mark(ArrowButton, SurfaceToolKind.Arrow);
        Mark(CloudButton, SurfaceToolKind.Cloud);
        Mark(StampButton, SurfaceToolKind.Stamp);
        MarkActive(PanButton, hand);
        MarkActive(NavSelectButton, select);
        MarkActive(SelectTextButton, _textMode);
        MarkActive(ZoomToolButton, _zoomMode);
    }

    private void Mark(Button button, SurfaceToolKind kind)
    {
        button.Background = (Brush)FindResource(!_idle && _kind == kind ? "App.ActiveTool" : "App.ToolBackground");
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

        if (e.Key == Key.Enter)
        {
            if (CurrentPage() is PageSurface page && page.Finish())
            {
                e.Handled = true;
            }

            return;
        }

        if (e.Key == Key.Escape)
        {
            if (!CancelPendingStroke())
            {
                ExitToIdle();
            }

            e.Handled = true;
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
            ExitToIdle();
            ShowPage(_pageNumber + 1);
            e.Handled = true;
            return;
        }

        if (e.Key is Key.PageUp or Key.Left)
        {
            ExitToIdle();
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
        if (_primary is not null)
        {
            _primary.Activated -= OnPaneActivated;
            _primary.PageChanged -= OnPaneChanged;
            _primary.SelectionChanged -= OnSelectionChanged;
            _primary.DrawCaptureLost -= OnDrawCaptureLost;
            _primary.EditorEscape -= OnEditorEscape;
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
