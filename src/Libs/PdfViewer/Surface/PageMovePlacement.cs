namespace PdfViewer.Surface;

internal static class PageMovePlacement
{
    private const int FirstPage = 1;

    internal const string NoPageMessage = "This bookmark has no page.";
    internal const string NotNumericMessage = "Enter a page number.";
    internal const string SamePageMessage = "Choose a different page.";
    internal const string NoOpMessage = "The page is already in that position.";

    // Visual pages are 1-based. MovePage uses 0-based sourceIndex and an insertion
    // index in the current order: Before target T inserts at T-1, After inserts at T.
    // PageOrder.Move treats insertion as a slot in the original array. Moving forward
    // (sourceIndex < insertionIndex) lands the page at insertionIndex-1 because the
    // source is removed first. Moving backward lands it at insertionIndex.
    // A no-op is insertionIndex == sourceIndex or insertionIndex == sourceIndex+1,
    // which covers the same page and a page that is already immediately before or after.
    internal static bool TryResolve(
        int? sourcePage,
        MovePagePlacement placement,
        string pageText,
        int pageCount,
        out int sourceIndex,
        out int insertionIndex,
        out string error)
    {
        sourceIndex = 0;
        insertionIndex = 0;
        error = string.Empty;
        if (!HasSourcePage(sourcePage, pageCount))
        {
            error = sourcePage is null ? NoPageMessage : OutOfRangeMessage(pageCount);
            return false;
        }

        var source = sourcePage!.Value;

        if (!ExtractPagesDialog.TryNumber(pageText, out var target))
        {
            error = NotNumericMessage;
            return false;
        }

        if (!ExtractPagesDialog.TryPage(pageText, pageCount, out target))
        {
            error = OutOfRangeMessage(pageCount);
            return false;
        }

        if (source == target)
        {
            error = SamePageMessage;
            return false;
        }

        sourceIndex = source - FirstPage;
        var targetIndex = target - FirstPage;
        insertionIndex = placement == MovePagePlacement.After ? targetIndex + 1 : targetIndex;
        if (insertionIndex == sourceIndex || insertionIndex == sourceIndex + 1)
        {
            error = NoOpMessage;
            sourceIndex = 0;
            insertionIndex = 0;
            return false;
        }

        return true;
    }

    internal static bool HasSourcePage(int? page, int pageCount)
    {
        return page is int source && source >= FirstPage && pageCount >= FirstPage && source <= pageCount;
    }

    internal static string OutOfRangeMessage(int pageCount)
    {
        return "Enter a page from 1 to " + pageCount + ".";
    }
}
