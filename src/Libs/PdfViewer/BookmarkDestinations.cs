namespace PdfViewer;

internal static class BookmarkDestinations
{
    public static IReadOnlyList<PdfBookmark> Remap(
        IReadOnlyList<PdfBookmark> bookmarks,
        int[] previousIdentities,
        PageOrder order)
    {
        ArgumentNullException.ThrowIfNull(bookmarks);
        ArgumentNullException.ThrowIfNull(previousIdentities);
        ArgumentNullException.ThrowIfNull(order);
        if (bookmarks.Count == 0)
        {
            return [];
        }

        var remapped = new PdfBookmark[bookmarks.Count];
        for (var index = 0; index < bookmarks.Count; index++)
        {
            remapped[index] = Remap(bookmarks[index], previousIdentities, order);
        }

        return remapped;
    }

    public static IReadOnlyList<PdfBookmark> Insert(
        IReadOnlyList<PdfBookmark> existing,
        IReadOnlyList<PdfBookmark> imported,
        int insertionIndex,
        int insertedCount)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(imported);
        if (insertionIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(insertionIndex));
        }

        if (insertedCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(insertedCount));
        }

        var shifted = Shift(existing, insertionIndex, insertedCount);
        var added = ShiftImported(imported, insertionIndex);
        if (added.Count == 0)
        {
            return shifted;
        }

        if (shifted.Count == 0)
        {
            return added;
        }

        var merged = new List<PdfBookmark>(shifted.Count + added.Count);
        var placed = false;
        foreach (var bookmark in shifted)
        {
            if (!placed && After(bookmark, insertionIndex, insertedCount))
            {
                merged.AddRange(added);
                placed = true;
            }

            merged.Add(bookmark);
        }

        if (!placed)
        {
            merged.AddRange(added);
        }

        return merged;
    }

    public static IReadOnlyList<PdfBookmark> Subset(IReadOnlyList<PdfBookmark> bookmarks, IReadOnlyList<int> visualPages)
    {
        ArgumentNullException.ThrowIfNull(bookmarks);
        ArgumentNullException.ThrowIfNull(visualPages);
        if (bookmarks.Count == 0)
        {
            return [];
        }

        var kept = new List<PdfBookmark>();
        foreach (var bookmark in bookmarks)
        {
            var mapped = Subset(bookmark, visualPages);
            if (mapped is not null)
            {
                kept.Add(mapped);
            }
        }

        return kept.Count == 0 ? [] : kept;
    }

    public static IReadOnlyList<PdfBookmark> PdfPages(IReadOnlyList<PdfBookmark> bookmarks, PageOrder order)
    {
        ArgumentNullException.ThrowIfNull(bookmarks);
        ArgumentNullException.ThrowIfNull(order);
        if (bookmarks.Count == 0)
        {
            return [];
        }

        var mapped = new PdfBookmark[bookmarks.Count];
        for (var index = 0; index < bookmarks.Count; index++)
        {
            mapped[index] = PdfPages(bookmarks[index], order);
        }

        return mapped;
    }

    public static string? TitleAt(IReadOnlyList<PdfBookmark> bookmarks, int visualPage)
    {
        ArgumentNullException.ThrowIfNull(bookmarks);
        if (visualPage < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(visualPage));
        }

        foreach (var bookmark in bookmarks)
        {
            var title = TitleAt(bookmark, visualPage);
            if (title is not null)
            {
                return title;
            }
        }

        return null;
    }

    private static PdfBookmark Remap(PdfBookmark bookmark, int[] previousIdentities, PageOrder order)
    {
        int? page = bookmark.Page;
        if (page is int sequential)
        {
            if (sequential < 1 || sequential > previousIdentities.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(bookmark));
            }

            page = order.IndexOf(previousIdentities[sequential - 1]) + 1;
        }

        return new PdfBookmark(bookmark.Title, page, Remap(bookmark.Children, previousIdentities, order));
    }

    private static IReadOnlyList<PdfBookmark> Shift(
        IReadOnlyList<PdfBookmark> bookmarks,
        int insertionIndex,
        int insertedCount)
    {
        if (bookmarks.Count == 0)
        {
            return [];
        }

        var shifted = new PdfBookmark[bookmarks.Count];
        for (var index = 0; index < bookmarks.Count; index++)
        {
            shifted[index] = Shift(bookmarks[index], insertionIndex, insertedCount);
        }

        return shifted;
    }

    private static PdfBookmark Shift(PdfBookmark bookmark, int insertionIndex, int insertedCount)
    {
        int? page = bookmark.Page;
        if (page is int sequential && sequential > insertionIndex)
        {
            page = sequential + insertedCount;
        }

        return new PdfBookmark(bookmark.Title, page, Shift(bookmark.Children, insertionIndex, insertedCount));
    }

    private static IReadOnlyList<PdfBookmark> ShiftImported(IReadOnlyList<PdfBookmark> bookmarks, int insertionIndex)
    {
        if (bookmarks.Count == 0)
        {
            return [];
        }

        var shifted = new PdfBookmark[bookmarks.Count];
        for (var index = 0; index < bookmarks.Count; index++)
        {
            shifted[index] = ShiftImported(bookmarks[index], insertionIndex);
        }

        return shifted;
    }

    private static PdfBookmark ShiftImported(PdfBookmark bookmark, int insertionIndex)
    {
        int? page = bookmark.Page;
        if (page is int sequential)
        {
            page = sequential + insertionIndex;
        }

        return new PdfBookmark(bookmark.Title, page, ShiftImported(bookmark.Children, insertionIndex));
    }

    private static bool After(PdfBookmark bookmark, int insertionIndex, int insertedCount)
    {
        var page = FirstPage(bookmark);
        return page is int sequential && sequential > insertionIndex + insertedCount;
    }

    private static int? FirstPage(PdfBookmark bookmark)
    {
        if (bookmark.Page is int page)
        {
            return page;
        }

        foreach (var child in bookmark.Children)
        {
            var nested = FirstPage(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private static PdfBookmark? Subset(PdfBookmark bookmark, IReadOnlyList<int> visualPages)
    {
        var children = new List<PdfBookmark>();
        foreach (var child in bookmark.Children)
        {
            var mapped = Subset(child, visualPages);
            if (mapped is not null)
            {
                children.Add(mapped);
            }
        }

        int? page = null;
        if (bookmark.Page is int visual)
        {
            var extracted = IndexOf(visualPages, visual);
            if (extracted >= 0)
            {
                page = extracted + 1;
            }
        }

        if (page is null && children.Count == 0)
        {
            return null;
        }

        return new PdfBookmark(bookmark.Title, page, children.Count == 0 ? [] : children);
    }

    private static int IndexOf(IReadOnlyList<int> pages, int page)
    {
        for (var index = 0; index < pages.Count; index++)
        {
            if (pages[index] == page)
            {
                return index;
            }
        }

        return -1;
    }

    private static PdfBookmark PdfPages(PdfBookmark bookmark, PageOrder order)
    {
        int? page = bookmark.Page;
        if (page is int sequential)
        {
            page = order.IdentityAt(sequential - 1);
        }

        return new PdfBookmark(bookmark.Title, page, PdfPages(bookmark.Children, order));
    }

    private static string? TitleAt(PdfBookmark bookmark, int visualPage)
    {
        if (bookmark.Page == visualPage && !string.IsNullOrWhiteSpace(bookmark.Title))
        {
            return bookmark.Title;
        }

        foreach (var child in bookmark.Children)
        {
            var title = TitleAt(child, visualPage);
            if (title is not null)
            {
                return title;
            }
        }

        return null;
    }
}
