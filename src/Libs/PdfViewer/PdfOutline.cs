using System.Runtime.InteropServices;
using System.Text;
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
        var byteCount = fpdf_doc.FPDFBookmarkGetTitle(bookmark, IntPtr.Zero, 0);
        if (byteCount <= 2 || byteCount > int.MaxValue)
        {
            return string.Empty;
        }

        var buffer = new byte[byteCount];
        var pin = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        try
        {
            fpdf_doc.FPDFBookmarkGetTitle(bookmark, pin.AddrOfPinnedObject(), byteCount);
        }
        finally
        {
            pin.Free();
        }

        var textBytes = (int)byteCount - 2;
        if ((textBytes & 1) != 0)
        {
            textBytes--;
        }

        return textBytes <= 0 ? string.Empty : Encoding.Unicode.GetString(buffer, 0, textBytes);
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
