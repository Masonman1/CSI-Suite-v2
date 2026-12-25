using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer.Tests;

internal static class ContinuousPaneView
{
    internal static Visibility Visibility(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        return Scroll(pane)?.Visibility ?? System.Windows.Visibility.Collapsed;
    }

    internal static bool HasView(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        return Scroll(pane) is not null;
    }

    internal static object? Content(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        return Scroll(pane)?.Content;
    }

    internal static int PageCount(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        return Pages(pane)?.Items.Count ?? 0;
    }

    internal static double Offset(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        return Scroll(pane)?.VerticalOffset ?? 0;
    }

    internal static Size Viewport(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (Scroll(pane) is not ScrollViewer scroll)
        {
            return default;
        }

        return new Size(scroll.ViewportWidth, scroll.ViewportHeight);
    }

    internal static double HorizontalOffset(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        return Scroll(pane)?.HorizontalOffset ?? 0;
    }

    internal static IReadOnlyList<int> PageIds(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        var pages = new List<int>();
        foreach (var item in Items(pane))
        {
            pages.Add(item.Page);
        }

        return pages;
    }

    internal static IReadOnlyList<Size> Sizes(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        var sizes = new List<Size>();
        foreach (var item in Items(pane))
        {
            sizes.Add(item.Size);
        }

        return sizes;
    }

    internal static double Gap(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (pane.Root.TryFindResource("App.PageGap") is double local)
        {
            return local;
        }

        return Application.Current?.TryFindResource("App.PageGap") is double gap ? gap : 0;
    }

    internal static void UpdateLayout(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        pane.Root.UpdateLayout();
        Scroll(pane)?.UpdateLayout();
    }

    internal static void UpdatePages(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        Pages(pane)?.UpdateLayout();
    }

    internal static void Measure(DocumentPane pane, Size size)
    {
        ArgumentNullException.ThrowIfNull(pane);
        Scroll(pane)?.Measure(size);
    }

    internal static void Arrange(DocumentPane pane, Rect rect)
    {
        ArgumentNullException.ThrowIfNull(pane);
        Scroll(pane)?.Arrange(rect);
    }

    internal static void ScrollTo(DocumentPane pane, double vertical)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (Scroll(pane) is not ScrollViewer scroll)
        {
            throw new InvalidOperationException("The pane has no continuous view.");
        }

        scroll.ScrollToVerticalOffset(vertical);
    }

    internal static IReadOnlyList<PageClip> VisibleClips(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (Scroll(pane) is not ScrollViewer scroll)
        {
            return [];
        }

        var viewport = Viewport(pane);
        if (viewport.Width <= 0 || viewport.Height <= 0)
        {
            viewport = new Size(scroll.ActualWidth, scroll.ActualHeight);
        }

        var zoom = pane.View.Zoom > 0 && double.IsFinite(pane.View.Zoom) ? pane.View.Zoom : 1;
        return ViewportPages.Intersecting(
            PageIds(pane),
            Sizes(pane),
            zoom,
            Gap(pane),
            scroll.HorizontalOffset,
            scroll.VerticalOffset,
            viewport);
    }

    internal static ContinuousPageVisual? Visual(DocumentPane pane, int page)
    {
        ArgumentNullException.ThrowIfNull(pane);
        return Pages(pane) is ItemsControl pages ? FindVisual(pages, page) : null;
    }

    internal static Rect Bounds(DocumentPane pane, ContinuousPageVisual visual, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(visual);
        if (Scroll(pane) is not ScrollViewer scroll)
        {
            throw new InvalidOperationException("The pane has no continuous view.");
        }

        return visual.TransformToAncestor(scroll).TransformBounds(new Rect(0, 0, width, height));
    }

    internal static ContinuousPageVisual? FindVisual(DependencyObject root, int page)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root is ContinuousPageVisual visual && visual.Page == page)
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

    private static ScrollViewer? Scroll(DocumentPane pane)
    {
        foreach (UIElement child in pane.Root.Children)
        {
            if (child is ScrollViewer scroll)
            {
                return scroll;
            }
        }

        return null;
    }

    private static ItemsControl? Pages(DocumentPane pane)
    {
        return Scroll(pane)?.Content as ItemsControl;
    }

    private static IEnumerable<ContinuousPageItem> Items(DocumentPane pane)
    {
        if (Pages(pane) is not ItemsControl pages)
        {
            yield break;
        }

        foreach (var item in pages.Items)
        {
            if (item is ContinuousPageItem page)
            {
                yield return page;
            }
        }
    }
}
