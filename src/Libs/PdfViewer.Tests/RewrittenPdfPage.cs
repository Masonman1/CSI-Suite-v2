using System.Text;
using System.Text.RegularExpressions;
using PdfViewer;
using PDFiumCore;
using Xunit;

namespace PdfViewer.Tests;

internal static class RewrittenPdfPage
{
    internal static IReadOnlyList<string> ContentRefs(byte[] pdf)
    {
        var text = Encoding.Latin1.GetString(pdf);
        var type = Regex.Match(text, @"/Type\s*/Page(?!s)");
        Assert.True(type.Success);
        var start = text.LastIndexOf(" obj", type.Index, StringComparison.Ordinal);
        var end = text.IndexOf("endobj", type.Index, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start);
        var page = text.Substring(start, end - start);
        var contents = Regex.Match(page, @"/Contents\s*(\[(.*?)\]|(\d+)\s+0\s+R)", RegexOptions.Singleline);
        Assert.True(contents.Success);
        var refs = new List<string>();
        if (!string.IsNullOrEmpty(contents.Groups[2].Value))
        {
            AddRefs(refs, contents.Groups[2].Value);
            return refs;
        }

        var objectNumber = contents.Groups[3].Value;
        var array = Regex.Match(
            text,
            @"(?m)^" + objectNumber + @" 0 obj\s*\[(.*?)\]\s*endobj",
            RegexOptions.Singleline);
        if (!array.Success)
        {
            refs.Add(objectNumber);
            return refs;
        }

        AddRefs(refs, array.Groups[1].Value);
        return refs;
    }

    internal static IReadOnlyList<PageObjectBounds> ObjectBounds(byte[] pdf)
    {
        using var document = PdfMemDocument.Open(pdf);
        var page = fpdfview.FPDF_LoadPage(document.Handle, 0);
        try
        {
            var count = fpdf_edit.FPDFPageCountObjects(page);
            Assert.True(count > 0);
            var bounds = new List<PageObjectBounds>(count);
            for (var index = 0; index < count; index++)
            {
                var item = fpdf_edit.FPDFPageGetObject(page, index);
                float left = 0;
                float bottom = 0;
                float right = 0;
                float top = 0;
                Assert.NotEqual(0, fpdf_edit.FPDFPageObjGetBounds(item, ref left, ref bottom, ref right, ref top));
                bounds.Add(new PageObjectBounds(left, bottom, right, top));
            }

            return bounds;
        }
        finally
        {
            fpdfview.FPDF_ClosePage(page);
        }
    }

    private static void AddRefs(List<string> refs, string array)
    {
        foreach (Match item in Regex.Matches(array, @"(\d+)\s+0\s+R"))
        {
            refs.Add(item.Groups[1].Value);
        }
    }

    internal readonly record struct PageObjectBounds(float Left, float Bottom, float Right, float Top);
}
