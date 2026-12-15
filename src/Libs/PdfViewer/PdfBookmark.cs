namespace PdfViewer;

public sealed class PdfBookmark
{
    public const string DefaultTitle = "Bookmark";

    internal PdfBookmark(string title, int? page, IReadOnlyList<PdfBookmark> children)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(children);
        if (page is < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        Title = title;
        Page = page;
        Children = children;
    }

    public string Title { get; }

    // 1-based page in the open document. Null when this item does not open one.
    public int? Page { get; }

    public IReadOnlyList<PdfBookmark> Children { get; }
}
