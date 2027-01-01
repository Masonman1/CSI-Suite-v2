using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer.Surface;

[SuppressMessage("NDepend", "ND1000:AvoidTypesTooBig", Justification = "single-concern pages panel owner.")]
internal sealed class PagesPanel
{
    internal const string GoToPageHeader = "Go to page";

    internal const string ExtractPagesHeader = "Extract pages";

    internal const string SplitDocumentHeader = "Split document";

    private readonly UIElement _surface;
    private readonly Func<ListBox> _list;
    private readonly Window _window;
    private readonly Func<DocumentSession?> _session;
    private readonly Action<string> _report;
    private readonly Popup _ghost;
    private readonly Border _ghostFrame;
    private readonly Image _ghostImage;
    private ThumbnailInsertBar? _bar;
    private Point _origin;
    private int _source = -1;
    private int _selected = -1;
    private int _insertion = -1;
    private bool _pressed;
    private bool _dragging;
    private bool _external;
    private ListBoxItem? _sourceItem;
    private double _sourceOpacity = 1;

    public PagesPanel(UIElement surface, Func<ListBox> list, Window window, Func<DocumentSession?> session, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(report);
        _surface = surface;
        _list = list;
        _window = window;
        _session = session;
        _report = report;
        _ghostImage = new Image { Stretch = Stretch.Uniform };
        _ghostFrame = new Border
        {
            Child = _ghostImage,
            Opacity = ThemeOpacity("App.ThumbGhostOpacity"),
            IsHitTestVisible = false
        };
        _ghost = new Popup
        {
            AllowsTransparency = true,
            Placement = PlacementMode.Relative,
            PlacementTarget = _window,
            IsHitTestVisible = false,
            Child = _ghostFrame
        };
        Hook(_surface);
        _window.PreviewKeyDown += OnPreviewKeyDown;
    }

    private ListBox List => _list();

    public event EventHandler? Moved;

    internal event Action<int>? GoToPage;

    internal event Action<IReadOnlyList<int>>? ExtractPages;

    internal event Action? SplitDocument;

    internal bool Dragging => _dragging || _external;

    internal int InsertionIndex => _insertion;

    internal Popup Ghost => _ghost;

    internal ThumbnailInsertBar? Bar => _bar;

    internal void PointerDown(int sourceIndex, Point point)
    {
        if (_session() is not DocumentSession session || sourceIndex < 0 || sourceIndex >= session.PageCount)
        {
            return;
        }

        _pressed = true;
        _dragging = false;
        _source = sourceIndex;
        _origin = point;
        _selected = SelectedIdentity();
        _insertion = -1;
    }

    internal void PointerMove(Point point)
    {
        if (!_pressed)
        {
            return;
        }

        if (!_dragging)
        {
            if (!PastThreshold(point))
            {
                return;
            }

            StartDrag();
        }

        Follow(point);
        ShowInsertion(point);
    }

    internal bool PointerUp(Point point, bool inside)
    {
        if (!_pressed)
        {
            return false;
        }

        if (_dragging && inside)
        {
            ShowInsertion(point);
        }

        var dragged = _dragging;
        var source = _source;
        var insertion = _insertion;
        var selected = _selected;
        Clear();
        if (!dragged)
        {
            SelectSource(source);
            return false;
        }

        RestoreSelection(selected);
        if (!inside || _session() is not DocumentSession session)
        {
            return true;
        }

        if (session.MovePage(source, insertion))
        {
            Moved?.Invoke(this, EventArgs.Empty);
        }

        return true;
    }

    internal void FileOver(Point point, IReadOnlyList<string> files)
    {
        if (_dragging || !SinglePdf(files) || _session() is not DocumentSession)
        {
            if (_external)
            {
                ClearExternal();
            }

            return;
        }

        if (!_external)
        {
            _selected = SelectedIdentity();
        }

        _external = true;
        ShowInsertion(point);
    }

    internal async Task<bool> FileDrop(Point point, IReadOnlyList<string> files, bool inside)
    {
        var selected = SelectedIdentity();
        if (inside)
        {
            FileOver(point, files);
            if (_external)
            {
                ShowInsertion(point);
            }
        }

        var insertion = _insertion;
        var path = SinglePdf(files) ? files[0] : null;
        Clear();
        RestoreSelection(selected);
        if (!inside || path is null || insertion < 0 || _session() is not DocumentSession session)
        {
            return false;
        }

        if (!await session.InsertPagesAsync(path, insertion).ConfigureAwait(true))
        {
            return false;
        }

        Moved?.Invoke(this, EventArgs.Empty);
        RestoreSelection(selected);
        return true;
    }

    internal void Cancel()
    {
        if (!_pressed && !_dragging && !_external)
        {
            return;
        }

        var selected = _selected;
        var dragged = _dragging || _external;
        Clear();
        if (List.IsMouseCaptured)
        {
            List.ReleaseMouseCapture();
        }

        if (dragged)
        {
            RestoreSelection(selected);
        }
    }

    internal void RightDown(Point point)
    {
        var source = SourceIndex(point);
        var identity = 0;
        var canGo = false;
        if (!_dragging
            && !_external
            && source >= 0
            && _session() is DocumentSession session
            && source < session.PageCount)
        {
            identity = session.IdentityAt(source);
            canGo = identity >= 1;
        }

        var page = identity;
        var enabled = canGo;
        var extractPages = PrefillPages(source, enabled);
        var canSplit = _session() is DocumentSession open && open.HasPath;
        var menu = NavigationContextMenu.Create(
            new NavigationMenuCommand(GoToPageHeader, () => enabled, () => GoToPage?.Invoke(page)));
        var extract = new MenuItem { Header = ExtractPagesHeader, IsEnabled = enabled && extractPages.Length > 0 };
        extract.Click += (_, _) =>
        {
            if (extract.IsEnabled)
            {
                ExtractPages?.Invoke(extractPages);
            }
        };
        menu.Items.Add(extract);
        var split = new MenuItem { Header = SplitDocumentHeader, IsEnabled = canSplit };
        split.Click += (_, _) =>
        {
            if (split.IsEnabled)
            {
                SplitDocument?.Invoke();
            }
        };
        menu.Items.Add(split);
        menu.PlacementTarget = List;
        menu.Placement = PlacementMode.MousePoint;
        List.ContextMenu = menu;
        menu.IsOpen = true;
    }

    internal int[] SelectedPages()
    {
        var pages = new List<int>();
        foreach (var item in List.SelectedItems)
        {
            if (item is PageThumbnail thumb && thumb.Number >= 1)
            {
                pages.Add(thumb.Number);
            }
        }

        return ExtractPagesDialog.DocumentOrder(pages);
    }

    private int[] PrefillPages(int source, bool enabled)
    {
        if (!enabled || source < 0)
        {
            return [];
        }

        var clicked = source + 1;
        var selected = SelectedPages();
        if (selected.Length > 1 && Array.IndexOf(selected, clicked) >= 0)
        {
            return selected;
        }

        return [clicked];
    }

    private void Hook(UIElement surface)
    {
        surface.AllowDrop = true;
        surface.PreviewMouseLeftButtonDown += OnPointerDown;
        surface.PreviewMouseMove += OnPointerMove;
        surface.PreviewMouseLeftButtonUp += OnPointerUp;
        surface.PreviewMouseRightButtonDown += OnRightButtonDown;
        surface.LostMouseCapture += OnCaptureLost;
        surface.PreviewDragEnter += OnFileDrag;
        surface.PreviewDragOver += OnFileDrag;
        surface.PreviewDragLeave += OnFileDragLeave;
        surface.PreviewDrop += OnFileDrop;
    }

    private void OnRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        RightDown(e.GetPosition(List));
        e.Handled = true;
    }

    private void OnPointerDown(object sender, MouseButtonEventArgs e)
    {
        var point = e.GetPosition(List);
        var source = SourceIndex(point);
        if (source < 0)
        {
            return;
        }

        PointerDown(source, point);
        List.CaptureMouse();
        e.Handled = true;
    }

    private void OnPointerMove(object sender, MouseEventArgs e)
    {
        if (!_pressed || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        PointerMove(e.GetPosition(List));
        if (_dragging)
        {
            e.Handled = true;
        }
    }

    private void OnPointerUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pressed)
        {
            return;
        }

        var point = e.GetPosition(List);
        var dragged = PointerUp(point, Inside(point));
        if (List.IsMouseCaptured)
        {
            List.ReleaseMouseCapture();
        }

        if (dragged)
        {
            e.Handled = true;
        }
    }

    private void OnCaptureLost(object sender, MouseEventArgs e)
    {
        if (_pressed)
        {
            Cancel();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || (!_dragging && !_external))
        {
            return;
        }

        Cancel();
        e.Handled = true;
    }

    private void OnFileDrag(object sender, DragEventArgs e)
    {
        var files = Files(e);
        FileOver(e.GetPosition(List), files);
        e.Effects = _external ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnFileDragLeave(object sender, DragEventArgs e)
    {
        var point = e.GetPosition(List);
        if (!Inside(point))
        {
            ClearExternal();
        }

        e.Handled = true;
    }

    private async void OnFileDrop(object sender, DragEventArgs e)
    {
        var point = e.GetPosition(List);
        try
        {
            await FileDrop(point, Files(e), Inside(point)).ConfigureAwait(true);
        }
        catch (IOException ex)
        {
            Report(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            Report(ex.Message);
        }
        catch (InvalidDataException ex)
        {
            Report(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            Report(ex.Message);
        }

        e.Handled = true;
    }

    private void StartDrag()
    {
        _dragging = true;
        RestoreSelection(_selected);
        DimSource();
        ShowGhost();
    }

    private void Follow(Point point)
    {
        var windowPoint = List.TranslatePoint(point, _window);
        _ghost.HorizontalOffset = windowPoint.X - (_ghostFrame.Width / 2);
        _ghost.VerticalOffset = windowPoint.Y - (_ghostFrame.Height / 2);
        _ghost.IsOpen = true;
    }

    private void ShowInsertion(Point point)
    {
        var wrap = ThumbnailWrapLayout.Find(List);
        if (wrap is null)
        {
            return;
        }

        var layout = ThumbnailWrapLayout.Read(List, wrap);
        _insertion = ThumbnailInsert.Index(layout, List.TranslatePoint(point, wrap));
        var thickness = ThemeSize("App.ThumbInsertThickness");
        var bar = ThumbnailInsert.Bar(layout, _insertion, thickness);
        var adorned = AdornerLayer.GetAdornerLayer(List);
        if (adorned is null)
        {
            return;
        }

        if (_bar is not null && !ReferenceEquals(_bar.AdornedElement, List))
        {
            DropBar();
        }

        if (_bar is null)
        {
            _bar = new ThumbnailInsertBar(List, ThemeBrush("App.ThumbInsert"));
            adorned.Add(_bar);
        }

        var origin = wrap.TranslatePoint(new Point(0, 0), List);
        _bar.Show(new Rect(bar.X + origin.X, bar.Y + origin.Y, bar.Width, bar.Height));
    }

    private void ShowGhost()
    {
        var item = SourceContainer();
        if (item is null)
        {
            return;
        }

        var width = item.ActualWidth;
        var height = item.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            width = ThemeSize("App.ThumbWidth");
            height = ThemeSize("App.PageRowHeight");
        }

        _ghostFrame.Width = width;
        _ghostFrame.Height = height;
        _ghostImage.Source = Snapshot(item, width, height);
        _ghost.IsOpen = true;
    }

    private void DimSource()
    {
        _sourceItem = SourceContainer();
        if (_sourceItem is null)
        {
            return;
        }

        _sourceOpacity = _sourceItem.Opacity;
        _sourceItem.Opacity = ThemeOpacity("App.ThumbSourceOpacity");
    }

    private void Clear()
    {
        if (_sourceItem is not null)
        {
            _sourceItem.Opacity = _sourceOpacity;
            _sourceItem = null;
        }

        _ghost.IsOpen = false;
        _ghostImage.Source = null;
        DropBar();
        _pressed = false;
        _dragging = false;
        _external = false;
        _source = -1;
        _insertion = -1;
        _selected = -1;
    }

    private void ClearExternal()
    {
        if (!_external)
        {
            return;
        }

        Clear();
    }

    private void DropBar()
    {
        if (_bar is null)
        {
            return;
        }

        AdornerLayer.GetAdornerLayer(_bar.AdornedElement)?.Remove(_bar);
        _bar = null;
    }

    private void Report(string message)
    {
        _report(message);
    }

    private static bool SinglePdf(IReadOnlyList<string> files)
    {
        return files.Count == 1
            && string.Equals(Path.GetExtension(files[0]), ".pdf", StringComparison.OrdinalIgnoreCase);
    }

    private static string[] Files(DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetData(DataFormats.FileDrop) is not string[] files)
        {
            return [];
        }

        return files;
    }

    private void SelectSource(int source)
    {
        if (source < 0 || source >= List.Items.Count)
        {
            return;
        }

        List.SelectedIndex = source;
    }

    private void RestoreSelection(int identity)
    {
        if (identity < 1 || _session() is not DocumentSession session)
        {
            return;
        }

        var index = session.IndexOf(identity);
        if (index < 0)
        {
            return;
        }

        List.SelectedIndex = index;
    }

    private int SelectedIdentity()
    {
        if (List.SelectedItem is PageThumbnail thumb)
        {
            return thumb.Identity;
        }

        return -1;
    }

    private int SourceIndex(Point point)
    {
        var wrap = ThumbnailWrapLayout.Find(List);
        if (wrap is null || _session() is not DocumentSession session)
        {
            return -1;
        }

        var layout = ThumbnailWrapLayout.Read(List, wrap);
        var wrapPoint = List.TranslatePoint(point, wrap);
        for (var index = 0; index < session.PageCount; index++)
        {
            if (ThumbnailInsert.Slot(layout, index).Contains(wrapPoint))
            {
                return index;
            }
        }

        return -1;
    }

    private ListBoxItem? SourceContainer()
    {
        if (_source < 0)
        {
            return null;
        }

        return List.ItemContainerGenerator.ContainerFromIndex(_source) as ListBoxItem;
    }

    private bool PastThreshold(Point point)
    {
        return Math.Abs(point.X - _origin.X) >= SystemParameters.MinimumHorizontalDragDistance
            || Math.Abs(point.Y - _origin.Y) >= SystemParameters.MinimumVerticalDragDistance;
    }

    private bool Inside(Point point)
    {
        return point.X >= 0 && point.Y >= 0 && point.X <= List.ActualWidth && point.Y <= List.ActualHeight;
    }

    private double ThemeSize(string key)
    {
        return (double)List.FindResource(key);
    }

    private double ThemeOpacity(string key)
    {
        return (double)List.FindResource(key);
    }

    private Brush ThemeBrush(string key)
    {
        return (Brush)List.FindResource(key);
    }

    private static BitmapSource Snapshot(Visual visual, double width, double height)
    {
        var bitmap = new RenderTargetBitmap(
            Math.Max(1, (int)Math.Ceiling(width)),
            Math.Max(1, (int)Math.Ceiling(height)),
            96,
            96,
            PixelFormats.Pbgra32);
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
        {
            context.DrawRectangle(
                new VisualBrush(visual) { Stretch = Stretch.Fill },
                null,
                new Rect(0, 0, width, height));
        }

        bitmap.Render(drawing);
        bitmap.Freeze();
        return bitmap;
    }
}
