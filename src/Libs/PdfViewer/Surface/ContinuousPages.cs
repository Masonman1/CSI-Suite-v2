using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class ContinuousPages
{
    private readonly Dictionary<int, ContinuousPageVisual> _shown = [];
    private IReadOnlyList<ContinuousPageItem> _items = [];
    private IReadOnlyList<int> _pages = [];
    private IReadOnlyList<Size> _sizes = [];
    private double _zoom = 1;
    private double _gap;
    private bool _quiet;

    public ContinuousPages()
    {
        Pages = new ItemsControl
        {
            Focusable = false
        };
        Pages.SetValue(VirtualizingPanel.IsVirtualizingProperty, true);
        Pages.SetValue(VirtualizingPanel.VirtualizationModeProperty, VirtualizationMode.Recycling);
        Pages.SetValue(ScrollViewer.CanContentScrollProperty, false);
        var panel = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        panel.SetValue(VirtualizingStackPanel.OrientationProperty, Orientation.Vertical);
        Pages.ItemsPanel = new ItemsPanelTemplate(panel);
        Pages.ItemTemplate = Template();
        Scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            CanContentScroll = false,
            Focusable = true,
            Content = Pages,
            Visibility = Visibility.Collapsed
        };
        Scroll.ScrollChanged += OnScrollChanged;
        Pages.ItemContainerGenerator.StatusChanged += OnContainers;
    }

    public ScrollViewer Scroll { get; }

    public ItemsControl Pages { get; }

    public double Zoom => _zoom;

    public double Gap => _gap;

    public double Offset => Scroll.VerticalOffset;

    public Size Viewport => new(Scroll.ViewportWidth, Scroll.ViewportHeight);

    public IReadOnlyList<int> PageIds => _pages;

    public IReadOnlyList<Size> Sizes => _sizes;

    public event EventHandler? ViewportChanged;

    public void Show(IReadOnlyList<ContinuousPageItem> items, double zoom, double gap)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items = items;
        _pages = Identities(items);
        _sizes = PageSizes(items);
        _zoom = zoom > 0 && double.IsFinite(zoom) ? zoom : 1;
        _gap = gap;
        Pages.ItemsSource = items;
        Scroll.Visibility = Visibility.Visible;
        ApplyZoom();
        Realize();
    }

    public void Hide()
    {
        foreach (var visual in _shown.Values)
        {
            visual.ClearClip();
        }

        _shown.Clear();
        Pages.ItemsSource = null;
        _items = [];
        _pages = [];
        _sizes = [];
        Scroll.Visibility = Visibility.Collapsed;
    }

    public void SetZoom(double zoom)
    {
        _zoom = zoom > 0 && double.IsFinite(zoom) ? zoom : 1;
        ApplyZoom();
        Realize();
    }

    public void ScrollTo(double horizontal, double vertical)
    {
        _quiet = true;
        try
        {
            Scroll.ScrollToHorizontalOffset(Math.Max(0, horizontal));
            Scroll.ScrollToVerticalOffset(Math.Max(0, vertical));
            Scroll.UpdateLayout();
        }
        finally
        {
            _quiet = false;
        }

        Realize();
    }

    public void ApplyClip(PageClipImage clip)
    {
        if (_shown.TryGetValue(clip.Page, out var visual))
        {
            visual.ApplyClip(clip.Image, clip.Clip);
        }
    }

    public void ApplySurface(int page, PageSurface surface)
    {
        if (_shown.TryGetValue(page, out var visual))
        {
            visual.ApplySurface(surface);
        }
    }

    public IReadOnlyList<PageClip> VisibleClips()
    {
        var viewport = Viewport;
        if (viewport.Width <= 0 || viewport.Height <= 0)
        {
            viewport = new Size(Scroll.ActualWidth, Scroll.ActualHeight);
        }

        return ViewportPages.Intersecting(
            _pages,
            _sizes,
            _zoom,
            _gap,
            Scroll.HorizontalOffset,
            Scroll.VerticalOffset,
            viewport);
    }

    public int CurrentPage()
    {
        if (_pages.Count == 0)
        {
            return 0;
        }

        var index = ViewportPages.PageAt(_sizes, Scroll.VerticalOffset, _zoom, _gap);
        return _pages[index];
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        Realize();
        if (_quiet)
        {
            return;
        }

        ViewportChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnContainers(object? sender, EventArgs e)
    {
        Realize();
    }

    private void Realize()
    {
        _shown.Clear();
        foreach (var item in _items)
        {
            if (VisualOf(item) is ContinuousPageVisual visual)
            {
                visual.Show(item.Page, item.Size, _zoom, _gap, PageLeft(item.Size));
                _shown[item.Page] = visual;
            }
        }
    }

    private void ApplyZoom()
    {
        foreach (var pair in _shown)
        {
            var item = ItemOf(pair.Key);
            if (item is not null)
            {
                pair.Value.Show(item.Page, item.Size, _zoom, _gap, PageLeft(item.Size));
            }
        }

        Pages.InvalidateMeasure();
        Scroll.UpdateLayout();
    }

    private double PageLeft(Size size)
    {
        var viewportWidth = Viewport.Width;
        if (viewportWidth <= 0)
        {
            viewportWidth = Scroll.ActualWidth;
        }

        return ViewportPages.PageLeft(size.Width * _zoom, viewportWidth);
    }

    private ContinuousPageVisual? VisualOf(ContinuousPageItem item)
    {
        var container = Pages.ItemContainerGenerator.ContainerFromItem(item);
        if (container is null)
        {
            return FindVisual(Pages, item.Page);
        }

        return FindVisual(container, item.Page);
    }

    private static ContinuousPageVisual? FindVisual(DependencyObject root, int page)
    {
        if (root is ContinuousPageVisual visual && (visual.Page == page || visual.Page == 0))
        {
            return visual;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            if (FindVisual(VisualTreeHelper.GetChild(root, index), page) is ContinuousPageVisual found)
            {
                return found;
            }
        }

        return null;
    }

    private ContinuousPageItem? ItemOf(int page)
    {
        foreach (var item in _items)
        {
            if (item.Page == page)
            {
                return item;
            }
        }

        return null;
    }

    private static DataTemplate Template()
    {
        var factory = new FrameworkElementFactory(typeof(ContinuousPageVisual));
        return new DataTemplate(typeof(ContinuousPageItem))
        {
            VisualTree = factory
        };
    }

    private static int[] Identities(IReadOnlyList<ContinuousPageItem> items)
    {
        var pages = new int[items.Count];
        for (var index = 0; index < items.Count; index++)
        {
            pages[index] = items[index].Page;
        }

        return pages;
    }

    private static Size[] PageSizes(IReadOnlyList<ContinuousPageItem> items)
    {
        var sizes = new Size[items.Count];
        for (var index = 0; index < items.Count; index++)
        {
            sizes[index] = items[index].Size;
        }

        return sizes;
    }
}
