using System.Globalization;
using System.Text;

namespace PdfViewer;

internal static class PdfOutlineWriter
{
    private const int Pdf14 = 14;

    public static byte[] Write(byte[] pdf, IReadOnlyList<PdfBookmark> bookmarks)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(bookmarks);
        var normalized = Normalize(pdf);
        var document = PdfCrossReference.Open(normalized);
        var pages = PdfPageTree.PageNumbers(document);
        var outline = OutlineObjects(bookmarks, pages, document.Size);
        var catalog = Catalog(document, outline.Root);
        var objects = new List<PdfObject>(outline.Objects.Count + 1);
        objects.AddRange(outline.Objects);
        objects.Add(new PdfObject(document.Root, catalog));
        return document.Append(objects);
    }

    private static byte[] Normalize(byte[] pdf)
    {
        using var document = PdfMemDocument.Open(pdf);
        return PdfFileWriter.SaveVersion(document.Handle, Pdf14, "PDFium could not save the document.");
    }

    private static Outline OutlineObjects(
        IReadOnlyList<PdfBookmark> bookmarks,
        IReadOnlyList<int> pages,
        int nextNumber)
    {
        if (bookmarks.Count == 0)
        {
            return new Outline(null, Array.Empty<PdfObject>());
        }

        var root = nextNumber++;
        var items = new List<Item>();
        foreach (var bookmark in bookmarks)
        {
            items.Add(Build(bookmark, root, pages, ref nextNumber));
        }

        var objects = new List<PdfObject>();
        WriteItems(items, objects);
        objects.Add(new PdfObject(root, RootDictionary(items)));
        return new Outline(root, objects);
    }

    private static Item Build(PdfBookmark bookmark, int parent, IReadOnlyList<int> pages, ref int nextNumber)
    {
        var number = nextNumber++;
        var children = new List<Item>(bookmark.Children.Count);
        foreach (var child in bookmark.Children)
        {
            children.Add(Build(child, number, pages, ref nextNumber));
        }

        int? page = null;
        if (bookmark.Page is int pageNumber)
        {
            if (pageNumber < 1 || pageNumber > pages.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(bookmark));
            }

            page = pages[pageNumber - 1];
        }

        return new Item(number, parent, bookmark.Title, page, children);
    }

    private static void WriteItems(IReadOnlyList<Item> items, List<PdfObject> objects)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            objects.Add(new PdfObject(item.Number, ItemDictionary(item, items, i)));
            WriteItems(item.Children, objects);
        }
    }

    private static string RootDictionary(IReadOnlyList<Item> items)
    {
        var text = new StringBuilder();
        text.Append("<< /Type /Outlines /First ");
        text.Append(items[0].Number);
        text.Append(" 0 R /Last ");
        text.Append(items[^1].Number);
        text.Append(" 0 R /Count ");
        text.Append(Count(items));
        text.Append(" >>");
        return text.ToString();
    }

    private static string ItemDictionary(Item item, IReadOnlyList<Item> siblings, int index)
    {
        var text = new StringBuilder();
        text.Append("<< /Title ");
        text.Append(Title(item.Title));
        text.Append(" /Parent ");
        text.Append(item.Parent);
        text.Append(" 0 R");
        if (index > 0)
        {
            text.Append(" /Prev ");
            text.Append(siblings[index - 1].Number);
            text.Append(" 0 R");
        }

        if (index + 1 < siblings.Count)
        {
            text.Append(" /Next ");
            text.Append(siblings[index + 1].Number);
            text.Append(" 0 R");
        }

        if (item.Children.Count > 0)
        {
            text.Append(" /First ");
            text.Append(item.Children[0].Number);
            text.Append(" 0 R /Last ");
            text.Append(item.Children[^1].Number);
            text.Append(" 0 R /Count ");
            text.Append(Count(item.Children));
        }

        if (item.Page is int page)
        {
            text.Append(" /Dest [");
            text.Append(page);
            text.Append(" 0 R /Fit]");
        }

        text.Append(" >>");
        return text.ToString();
    }

    private static int Count(IReadOnlyList<Item> items)
    {
        var count = 0;
        foreach (var item in items)
        {
            count += 1 + Count(item.Children);
        }

        return count;
    }

    private static string Title(string title)
    {
        if (title.Length == 0)
        {
            return "()";
        }

        var bytes = Encoding.BigEndianUnicode.GetBytes(title);
        var text = new StringBuilder(bytes.Length * 2 + 6);
        text.Append("<FEFF");
        foreach (var value in bytes)
        {
            text.Append(value.ToString("X2", CultureInfo.InvariantCulture));
        }

        text.Append('>');
        return text.ToString();
    }

    private static string Catalog(PdfCrossReference document, int? outlines)
    {
        var catalog = document.Dict(document.Root);
        var text = new StringBuilder();
        text.Append("<<");
        foreach (var (name, value) in catalog.Items)
        {
            if (name == "Outlines")
            {
                continue;
            }

            text.Append(' ');
            text.Append(PdfTokenReader.WriteName(name));
            text.Append(' ');
            text.Append(PdfTokenReader.Write(value));
        }

        if (outlines is int root)
        {
            text.Append(" /Outlines ");
            text.Append(root);
            text.Append(" 0 R");
        }

        text.Append(" >>");
        return text.ToString();
    }

    private readonly record struct Outline(int? Root, IReadOnlyList<PdfObject> Objects);

    private sealed class Item
    {
        public Item(int number, int parent, string title, int? page, List<Item> children)
        {
            Number = number;
            Parent = parent;
            Title = title;
            Page = page;
            Children = children;
        }

        public int Number { get; }

        public int Parent { get; }

        public string Title { get; }

        public int? Page { get; }

        public List<Item> Children { get; }
    }
}
