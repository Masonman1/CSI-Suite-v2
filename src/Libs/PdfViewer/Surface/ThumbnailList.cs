using System.Windows.Media.Imaging;

namespace PdfViewer;

internal sealed class ThumbnailList
{
    private const int FirstPage = 1;

    private PageThumbnail[] _items = [];

    public int Count => _items.Length;

    public void Clear()
    {
        _items = [];
    }

    public void Reset(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var thumbs = new PageThumbnail[session.PageCount];
        for (var identity = FirstPage; identity <= session.PageCount; identity++)
        {
            thumbs[Slot(identity)] = Create(session, identity);
        }

        _items = thumbs;
    }

    public void Ensure(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_items.Length == session.PageCount)
        {
            return;
        }

        var thumbs = new PageThumbnail[session.PageCount];
        var copy = Math.Min(_items.Length, thumbs.Length);
        Array.Copy(_items, thumbs, copy);
        for (var identity = copy + FirstPage; identity <= session.PageCount; identity++)
        {
            thumbs[Slot(identity)] = Create(session, identity);
        }

        _items = thumbs;
    }

    public PageThumbnail[] Ordered(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var ordered = new PageThumbnail[session.PageCount];
        for (var index = 0; index < session.PageCount; index++)
        {
            var thumb = _items[Slot(session.IdentityAt(index))];
            thumb.Renumber(index + FirstPage);
            ordered[index] = thumb;
        }

        return ordered;
    }

    public void Apply(int identity, BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        var slot = Slot(identity);
        if (identity < FirstPage || slot >= _items.Length)
        {
            return;
        }

        _items[slot].Apply(image);
    }

    private static int Slot(int identity)
    {
        return identity - FirstPage;
    }

    private static PageThumbnail Create(DocumentSession session, int identity)
    {
        var thumb = new PageThumbnail(identity);
        if (session.Thumbnails.TryGet(identity, out var image))
        {
            thumb.Apply(image);
        }

        return thumb;
    }
}
