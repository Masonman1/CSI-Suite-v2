using PDFiumCore;

namespace PdfViewer;

internal static class PdfOutline
{
    // fpdf_doc.h PDFACTION_GOTO. Other actions do not open a page in this document.
    private const ulong GoToAction = 1;

    public static IReadOnlyList<PdfBookmark> Read(FpdfDocumentT document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return ReadChildren(document, null, new HashSet<IntPtr>());
    }

    private static IReadOnlyList<PdfBookmark> ReadChildren(
        FpdfDocumentT document,
        FpdfBookmarkT? parent,
        HashSet<IntPtr> seen)
    {
        var bookmarks = new List<PdfBookmark>();
        var current = fpdf_doc.FPDFBookmarkGetFirstChild(document, parent!);
        while (current is not null)
        {
            var handle = current.__Instance;
            if (handle == IntPtr.Zero || !seen.Add(handle))
            {
                break;
            }

            bookmarks.Add(new PdfBookmark(Title(current), Page(document, current), ReadChildren(document, current, seen)));
            current = fpdf_doc.FPDFBookmarkGetNextSibling(document, current);
        }

        return bookmarks.Count == 0 ? Array.Empty<PdfBookmark>() : bookmarks.ToArray();
    }

    private static string Title(FpdfBookmarkT bookmark)
    {
        return PdfText.Read((buffer, length) => fpdf_doc.FPDFBookmarkGetTitle(bookmark, buffer, length));
    }

    private static int? Page(FpdfDocumentT document, FpdfBookmarkT bookmark)
    {
        var action = fpdf_doc.FPDFBookmarkGetAction(bookmark);
        FpdfDestT? dest;
        if (action is not null)
        {
            if (fpdf_doc.FPDFActionGetType(action) != GoToAction)
            {
                return null;
            }

            dest = fpdf_doc.FPDFActionGetDest(document, action);
        }
        else
        {
            dest = fpdf_doc.FPDFBookmarkGetDest(document, bookmark);
        }

        if (dest is null)
        {
            return null;
        }

        var index = fpdf_doc.FPDFDestGetDestPageIndex(document, dest);
        if (index < 0 || index >= fpdfview.FPDF_GetPageCount(document))
        {
            return null;
        }

        return index + 1;
    }
}
