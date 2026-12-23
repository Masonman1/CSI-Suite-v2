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

    private static PdfBookmark PdfPages(PdfBookmark bookmark, PageOrder order)
    {
        int? page = bookmark.Page;
        if (page is int sequential)
        {
            page = order.IdentityAt(sequential - 1);
        }

        return new PdfBookmark(bookmark.Title, page, PdfPages(bookmark.Children, order));
    }
}
