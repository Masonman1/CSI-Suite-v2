namespace PdfViewer;

internal static class PdfPageTree
{
    public static IReadOnlyList<int> PageNumbers(PdfCrossReference document)
    {
        var catalog = document.Dict(document.Root);
        var pages = new List<int>();
        Walk(document, PdfCrossReference.Reference(catalog, "Pages"), pages);
        return pages;
    }

    private static void Walk(PdfCrossReference document, int number, List<int> pages)
    {
        var node = document.Dict(number);
        if (Name(node, "Type") == "Page")
        {
            pages.Add(number);
            return;
        }

        if (document.Dereference(node.Get("Kids")) is not PdfArray kids)
        {
            throw new InvalidOperationException("PDFium saved a document with an unreadable page tree.");
        }

        foreach (var kid in kids.Items)
        {
            if (kid is not PdfRef child)
            {
                throw new InvalidOperationException("PDFium saved a document with an unreadable page tree.");
            }

            Walk(document, child.Number, pages);
        }
    }

    private static string? Name(PdfDict dict, string name)
    {
        return dict.Get(name) is PdfName value ? value.Text : null;
    }
}
