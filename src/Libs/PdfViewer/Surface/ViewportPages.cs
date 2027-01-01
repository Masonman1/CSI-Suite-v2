using System.Windows;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal static class ViewportPages
{
    public static double PageTop(IReadOnlyList<Size> sizes, int index, double zoom, double gap)
    {
        ArgumentNullException.ThrowIfNull(sizes);
        var top = 0d;
        for (var current = 0; current < index && current < sizes.Count; current++)
        {
            top += SlotHeight(sizes[current], zoom, gap);
        }

        return top;
    }

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "public surface.")]
    public static double Extent(IReadOnlyList<Size> sizes, double zoom, double gap)
    {
        ArgumentNullException.ThrowIfNull(sizes);
        if (sizes.Count == 0)
        {
            return 0;
        }

        return PageTop(sizes, sizes.Count - 1, zoom, gap) + SlotHeight(sizes[^1], zoom, gap);
    }

    public static double PageLeft(double pageWidth, double viewportWidth)
    {
        if (pageWidth <= 0 || viewportWidth <= 0 || !double.IsFinite(pageWidth) || !double.IsFinite(viewportWidth))
        {
            return 0;
        }

        return pageWidth < viewportWidth ? (viewportWidth - pageWidth) / 2 : 0;
    }

    public static double LocalHorizontal(double viewOffset, double pageWidth, double viewportWidth, double zoom)
    {
        if (zoom <= 0 || pageWidth <= 0 || viewportWidth <= 0
            || !double.IsFinite(zoom) || !double.IsFinite(pageWidth) || !double.IsFinite(viewportWidth) || !double.IsFinite(viewOffset))
        {
            return 0;
        }

        return CenterX((viewOffset + (viewportWidth / 2)) / zoom, pageWidth, viewportWidth, zoom);
    }

    public static double ViewHorizontal(double localHorizontal, double pageWidth, double viewportWidth, double zoom)
    {
        if (zoom <= 0 || pageWidth <= 0 || viewportWidth <= 0
            || !double.IsFinite(zoom) || !double.IsFinite(pageWidth) || !double.IsFinite(viewportWidth) || !double.IsFinite(localHorizontal))
        {
            return 0;
        }

        if ((pageWidth * zoom) < viewportWidth)
        {
            return 0;
        }

        return (CenterX(localHorizontal, pageWidth, viewportWidth, zoom) * zoom) - (viewportWidth / 2);
    }

    public static double CenterX(double localHorizontal, double pageWidth, double viewportWidth, double zoom)
    {
        if (zoom <= 0 || pageWidth <= 0 || viewportWidth <= 0
            || !double.IsFinite(zoom) || !double.IsFinite(pageWidth) || !double.IsFinite(viewportWidth) || !double.IsFinite(localHorizontal))
        {
            return 0;
        }

        return (pageWidth * zoom) < viewportWidth ? pageWidth / 2 : localHorizontal;
    }

    public static double SlotHeight(Size size, double zoom, double gap)
    {
        return (size.Height * zoom) + gap;
    }

    public static int PageAt(IReadOnlyList<Size> sizes, double offset, double zoom, double gap)
    {
        ArgumentNullException.ThrowIfNull(sizes);
        if (sizes.Count == 0)
        {
            return 0;
        }

        var top = 0d;
        for (var index = 0; index < sizes.Count; index++)
        {
            var pageBottom = top + (sizes[index].Height * zoom);
            if (offset <= pageBottom || index == sizes.Count - 1)
            {
                return index;
            }

            top += SlotHeight(sizes[index], zoom, gap);
        }

        return sizes.Count - 1;
    }

    public static IReadOnlyList<PageClip> Intersecting(
        IReadOnlyList<int> pages,
        IReadOnlyList<Size> sizes,
        double zoom,
        double gap,
        double offsetX,
        double offsetY,
        Size viewport)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(sizes);
        if (pages.Count != sizes.Count || zoom <= 0 || viewport.Width <= 0 || viewport.Height <= 0)
        {
            return [];
        }

        var clips = new List<PageClip>();
        var view = new Rect(offsetX, offsetY, viewport.Width, viewport.Height);
        for (var index = 0; index < pages.Count; index++)
        {
            var size = sizes[index];
            var pageWidth = size.Width * zoom;
            var pageLeft = PageLeft(pageWidth, viewport.Width);
            var pageRect = new Rect(pageLeft, PageTop(sizes, index, zoom, gap), pageWidth, size.Height * zoom);
            var hit = Rect.Intersect(pageRect, view);
            if (hit.IsEmpty || hit.Width <= 0 || hit.Height <= 0)
            {
                continue;
            }

            clips.Add(new PageClip(
                pages[index],
                new Rect(
                    (hit.X - pageRect.X) / zoom,
                    (hit.Y - pageRect.Y) / zoom,
                    hit.Width / zoom,
                    hit.Height / zoom)));
        }

        return clips;
    }

    public static (int Page, double Offset) Anchor(IReadOnlyList<int> pages, IReadOnlyList<Size> sizes, double offset, double zoom, double gap)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(sizes);
        if (pages.Count == 0)
        {
            return (0, 0);
        }

        var index = PageAt(sizes, offset, zoom, gap);
        var top = PageTop(sizes, index, zoom, gap);
        return (pages[index], offset - top);
    }

    public static double OffsetOf(IReadOnlyList<int> pages, IReadOnlyList<Size> sizes, int page, double within, double zoom, double gap)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(sizes);
        for (var index = 0; index < pages.Count; index++)
        {
            if (pages[index] == page)
            {
                return PageTop(sizes, index, zoom, gap) + within;
            }
        }

        return 0;
    }
}
