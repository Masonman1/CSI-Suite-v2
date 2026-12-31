namespace PdfViewer;

internal static class BookmarkPageOrder
{
    public static HashSet<PdfBookmark> OutOfOrder(IReadOnlyList<PdfBookmark> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        var flagged = new HashSet<PdfBookmark>();
        int? last = null;
        Walk(roots, flagged, ref last);
        return flagged;
    }

    private static void Walk(IReadOnlyList<PdfBookmark> bookmarks, HashSet<PdfBookmark> flagged, ref int? last)
    {
        foreach (var bookmark in bookmarks)
        {
            if (bookmark.Page is int page)
            {
                if (last is int previous && page < previous)
                {
                    flagged.Add(bookmark);
                }

                last = page;
            }

            Walk(bookmark.Children, flagged, ref last);
        }
    }
}
