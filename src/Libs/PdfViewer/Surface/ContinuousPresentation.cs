using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

[SuppressMessage("NDepend", "ND1000:AvoidTypesTooBig", Justification = "single-concern continuous presentation owner.")]
internal sealed class ContinuousPresentation
{
    private readonly Dictionary<int, ContinuousPageVisual> _shown = [];
    private IReadOnlyList<ContinuousPageItem> _items = [];
    private Dictionary<int, ContinuousPageItem> _itemsByPage = [];
    private IReadOnlyList<int> _pages = [];
    private IReadOnlyList<Size> _sizes = [];
    private double _zoom = 1;
    private double _gap;
    private bool _quiet;

    public ContinuousPresentation()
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

    public void Show(DocumentSession session, double zoom, double gap)
    {
        ArgumentNullException.ThrowIfNull(session);
        Show(ItemsOf(session), zoom, gap);
    }

    public void Show(IReadOnlyList<ContinuousPageItem> items, double zoom, double gap)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items = items;
        _itemsByPage = ItemsByPage(items);
        _pages = Identities(items);
        _sizes = PageSizes(items);
        _zoom = zoom > 0 && double.IsFinite(zoom) ? zoom : 1;
        _gap = gap;
        Pages.ItemsSource = items;
        Scroll.Visibility = Visibility.Visible;
        ApplyZoom();
        Realize();
    }

    public bool ApplySizes(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_items.Count == 0)
        {
            return false;
        }

        var changed = false;
        var sizes = new Size[_items.Count];
        for (var index = 0; index < _items.Count; index++)
        {
            var item = _items[index];
            var size = LayoutSize(session, item.Page);
            if (item.Size != size)
            {
                item.Size = size;
                changed = true;
            }

            sizes[index] = item.Size;
        }

        if (!changed)
        {
            return false;
        }

        _sizes = sizes;
        ApplyZoom();
        Realize();
        return true;
    }

    public void Hide()
    {
        var generator = Pages.ItemContainerGenerator;
        for (var index = 0; index < _items.Count; index++)
        {
            if (generator.ContainerFromIndex(index) is DependencyObject container
                && VisualIn(container) is ContinuousPageVisual visual)
            {
                visual.ClearClip();
            }
        }

        _shown.Clear();
        Pages.ItemsSource = null;
        _items = [];
        _itemsByPage = [];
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

    public void ScrollToAnchor(Position position, double viewportWidth)
    {
        if (_pages.Count == 0)
        {
            return;
        }

        var zoom = position.Zoom > 0 && double.IsFinite(position.Zoom)
            ? SurfacePageView.ClampZoom(position.Zoom)
            : _zoom;
        if (_zoom != zoom)
        {
            SetZoom(zoom);
        }

        var page = position.AnchorPage >= 1 ? position.AnchorPage : 1;
        ScrollTo(
            ViewportPages.ViewHorizontal(
                position.HorizontalOffset,
                PageWidth(page),
                viewportWidth,
                zoom),
            ViewportPages.OffsetOf(
                _pages,
                _sizes,
                page,
                position.OffsetWithinPage,
                zoom,
                _gap));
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

        SizeRealized();
        Realize();
    }

    public void ClearShown()
    {
        foreach (var visual in _shown.Values)
        {
            visual.ClearClip();
        }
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

    internal void SetFragments(int page, IReadOnlyList<PageFragment> fragments)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        if (_shown.TryGetValue(page, out var visual))
        {
            visual.SetFragments(fragments);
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
        SizeRealized();
        Realize();
    }

    private void Realize()
    {
        var visible = new HashSet<int>();
        foreach (var clip in VisibleClips())
        {
            visible.Add(clip.Page);
        }

        var next = new Dictionary<int, ContinuousPageVisual>();
        foreach (var page in visible)
        {
            if (!_itemsByPage.TryGetValue(page, out var item))
            {
                continue;
            }

            if (Pages.ItemContainerGenerator.ContainerFromItem(item) is not DependencyObject container)
            {
                continue;
            }

            if (VisualIn(container) is ContinuousPageVisual visual)
            {
                visual.Show(item.Page, item.Size, _zoom, _gap, PageLeft(item.Size));
                next[item.Page] = visual;
            }
        }

        var kept = new HashSet<ContinuousPageVisual>(next.Values);

        foreach (var visual in _shown.Values)
        {
            if (!kept.Contains(visual))
            {
                visual.ClearClip();
            }
        }

        _shown.Clear();
        foreach (var pair in next)
        {
            _shown[pair.Key] = pair.Value;
        }
    }

    private void ApplyZoom()
    {
        var generator = Pages.ItemContainerGenerator;
        for (var index = 0; index < _items.Count; index++)
        {
            if (generator.ContainerFromIndex(index) is not DependencyObject container)
            {
                continue;
            }

            if (VisualIn(container) is ContinuousPageVisual visual)
            {
                var item = _items[index];
                visual.Show(item.Page, item.Size, _zoom, _gap, PageLeft(item.Size));
            }
        }

        Pages.InvalidateMeasure();
        Scroll.UpdateLayout();
    }

    private void SizeRealized()
    {
        var generator = Pages.ItemContainerGenerator;
        for (var index = 0; index < _items.Count; index++)
        {
            if (generator.ContainerFromIndex(index) is not DependencyObject container)
            {
                continue;
            }

            if (VisualIn(container) is not ContinuousPageVisual visual)
            {
                continue;
            }

            var item = _items[index];
            if (visual.Page != item.Page)
            {
                visual.Show(item.Page, item.Size, _zoom, _gap, PageLeft(item.Size));
            }
        }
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

    private double PageWidth(int page)
    {
        return _itemsByPage.TryGetValue(page, out var item) ? item.Size.Width : 0;
    }

    private static ContinuousPageVisual? VisualIn(DependencyObject container)
    {
        if (container is ContinuousPageVisual visual)
        {
            return visual;
        }

        if (container is FrameworkElement element)
        {
            element.ApplyTemplate();
        }

        if (VisualTreeHelper.GetChildrenCount(container) == 0)
        {
            return null;
        }

        return VisualTreeHelper.GetChild(container, 0) as ContinuousPageVisual;
    }

    private static DataTemplate Template()
    {
        var factory = new FrameworkElementFactory(typeof(ContinuousPageVisual));
        return new DataTemplate(typeof(ContinuousPageItem))
        {
            VisualTree = factory
        };
    }

    private static List<ContinuousPageItem> ItemsOf(DocumentSession session)
    {
        var items = new List<ContinuousPageItem>(session.PageCount);
        for (var index = 0; index < session.PageCount; index++)
        {
            var page = session.IdentityAt(index);
            items.Add(new ContinuousPageItem(page, LayoutSize(session, page)));
        }

        return items;
    }

    private static Size LayoutSize(DocumentSession session, int page)
    {
        if (session.TryPageSize(page, out var size))
        {
            return size;
        }

        return session.TryPageSize(1, out var first) ? first : default;
    }

    private static Dictionary<int, ContinuousPageItem> ItemsByPage(IReadOnlyList<ContinuousPageItem> items)
    {
        var map = new Dictionary<int, ContinuousPageItem>(items.Count);
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            map[item.Page] = item;
        }

        return map;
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
