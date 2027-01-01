using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal sealed class NavigationList
{
    private const int FirstPage = 1;

    private readonly Dictionary<DocumentSession, Entry> _sessions = [];
    private Grid? _pageHost;
    private Grid? _bookmarkHost;
    private Func<PdfBookmark, IReadOnlySet<PdfBookmark>, TreeViewItem>? _createBookmark;
    private Entry? _empty;
    private DocumentSession? _shown;

    public ListBox CurrentList => ShownEntry().List;

    public TreeView CurrentTree => ShownEntry().Tree;

    public bool Has(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return _sessions.ContainsKey(session);
    }

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "test seam (ThumbnailListTests).")]
    public int Count(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return _sessions.TryGetValue(session, out var entry) ? entry.Thumbs.Length : 0;
    }

    public void Attach(
        Grid pageHost,
        Grid bookmarkHost,
        Func<PdfBookmark, IReadOnlySet<PdfBookmark>, TreeViewItem> createBookmark)
    {
        ArgumentNullException.ThrowIfNull(pageHost);
        ArgumentNullException.ThrowIfNull(bookmarkHost);
        ArgumentNullException.ThrowIfNull(createBookmark);
        _pageHost = pageHost;
        _bookmarkHost = bookmarkHost;
        _createBookmark = createBookmark;
        _empty = CreateEntry();
        Show(null);
    }

    public void Show(DocumentSession? session)
    {
        if (session is null)
        {
            _shown = null;
            HideAll();
            var empty = EmptyEntry();
            empty.List.ItemsSource = null;
            empty.Tree.Items.Clear();
            empty.List.Visibility = Visibility.Visible;
            empty.Tree.Visibility = Visibility.Visible;
            return;
        }

        var entry = Record(session);
        BindList(entry, Ordered(session));
        BindBookmarks(session, entry);
        _shown = session;
        HideAll();
        entry.List.Visibility = Visibility.Visible;
        entry.Tree.Visibility = Visibility.Visible;
    }

    public void ApplyOrder(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!_sessions.TryGetValue(session, out var entry))
        {
            return;
        }

        BindList(entry, Ordered(session));
    }

    public void BindBookmarks(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_sessions.TryGetValue(session, out var entry))
        {
            BindBookmarks(session, entry);
        }
    }

    public void Release(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!_sessions.Remove(session, out var entry))
        {
            return;
        }

        session.Thumbnails.Ready -= entry.Ready;
        Drop(entry);
        if (ReferenceEquals(_shown, session))
        {
            _shown = null;
        }
    }

    public void Clear()
    {
        foreach (var session in _sessions.Keys.ToArray())
        {
            Release(session);
        }

        Show(null);
    }

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "test seam (ThumbnailListTests).")]
    public void Reset(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var entry = Record(session);
        entry.Thumbs = Build(session, FirstPage);
        entry.Ordered = [];
    }

    public void Ensure(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var entry = Record(session);
        if (entry.Thumbs.Length == session.PageCount)
        {
            return;
        }

        var from = Math.Min(entry.Thumbs.Length, session.PageCount) + FirstPage;
        var thumbs = Build(session, from);
        var copy = Math.Min(entry.Thumbs.Length, thumbs.Length);
        Array.Copy(entry.Thumbs, thumbs, copy);
        entry.Thumbs = thumbs;
        entry.Ordered = [];
    }

    public PageThumbnail[] Ordered(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!_sessions.TryGetValue(session, out var entry))
        {
            return [];
        }

        if (entry.Ordered.Length == session.PageCount && Matches(session, entry.Ordered))
        {
            return entry.Ordered;
        }

        var ordered = new PageThumbnail[session.PageCount];
        for (var index = 0; index < session.PageCount; index++)
        {
            var thumb = entry.Thumbs[Slot(session.IdentityAt(index))];
            thumb.Renumber(index + FirstPage);
            ordered[index] = thumb;
        }

        entry.Ordered = ordered;
        return ordered;
    }

    public void Apply(DocumentSession session, int identity, BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(image);
        if (!_sessions.TryGetValue(session, out var entry))
        {
            return;
        }

        var slot = Slot(identity);
        if (identity < FirstPage || slot >= entry.Thumbs.Length)
        {
            return;
        }

        entry.Thumbs[slot].Apply(image);
    }

    private Entry Record(DocumentSession session)
    {
        if (_sessions.TryGetValue(session, out var existing))
        {
            return existing;
        }

        var entry = CreateEntry();
        entry.Ready = (_, e) => Apply(session, e.Page, e.Image);
        session.Thumbnails.Ready += entry.Ready;
        _sessions[session] = entry;
        if (entry.Thumbs.Length != session.PageCount)
        {
            entry.Thumbs = Build(session, FirstPage);
        }

        return entry;
    }

    private Entry CreateEntry()
    {
        var pageHost = _pageHost ?? throw new InvalidOperationException("The navigation list is not attached.");
        var bookmarkHost = _bookmarkHost ?? throw new InvalidOperationException("The navigation list is not attached.");
        var list = new ListBox
        {
            Style = (Style)pageHost.FindResource("SessionPageList")
        };
        var tree = new TreeView
        {
            Style = (Style)bookmarkHost.FindResource("SessionBookmarkTree")
        };
        list.AllowDrop = true;
        pageHost.Children.Add(list);
        bookmarkHost.Children.Add(tree);
        return new Entry
        {
            List = list,
            Tree = tree
        };
    }

    private void HideAll()
    {
        var empty = EmptyEntry();
        empty.List.Visibility = Visibility.Hidden;
        empty.Tree.Visibility = Visibility.Hidden;
        foreach (var entry in _sessions.Values)
        {
            entry.List.Visibility = Visibility.Hidden;
            entry.Tree.Visibility = Visibility.Hidden;
        }
    }

    private void Drop(Entry entry)
    {
        var pageHost = _pageHost ?? throw new InvalidOperationException("The navigation list is not attached.");
        var bookmarkHost = _bookmarkHost ?? throw new InvalidOperationException("The navigation list is not attached.");
        entry.List.ItemsSource = null;
        entry.Tree.Items.Clear();
        pageHost.Children.Remove(entry.List);
        bookmarkHost.Children.Remove(entry.Tree);
    }

    private static PageThumbnail[] Build(DocumentSession session, int from)
    {
        var thumbs = new PageThumbnail[session.PageCount];
        for (var identity = from; identity <= session.PageCount; identity++)
        {
            thumbs[Slot(identity)] = CreateThumb(session, identity);
        }

        return thumbs;
    }

    private static void BindList(Entry entry, PageThumbnail[] ordered)
    {
        if (!ReferenceEquals(entry.List.ItemsSource, ordered))
        {
            entry.List.ItemsSource = ordered;
        }
    }

    private void BindBookmarks(DocumentSession session, Entry entry)
    {
        if (ReferenceEquals(entry.BookmarkSource, session.Bookmarks) && Holds(entry))
        {
            return;
        }

        var create = _createBookmark ?? throw new InvalidOperationException("The navigation list is not attached.");
        var outOfOrder = BookmarkPageOrder.OutOfOrder(session.Bookmarks);
        entry.Tree.Items.Clear();
        var items = new TreeViewItem[session.Bookmarks.Count];
        for (var index = 0; index < session.Bookmarks.Count; index++)
        {
            items[index] = create(session.Bookmarks[index], outOfOrder);
            entry.Tree.Items.Add(items[index]);
        }

        entry.Bookmarks = items;
        entry.BookmarkSource = session.Bookmarks;
    }

    private static bool Holds(Entry entry)
    {
        if (entry.Tree.Items.Count != entry.Bookmarks.Length)
        {
            return false;
        }

        for (var index = 0; index < entry.Bookmarks.Length; index++)
        {
            if (!ReferenceEquals(entry.Tree.Items[index], entry.Bookmarks[index]))
            {
                return false;
            }
        }

        return true;
    }

    private Entry ShownEntry()
    {
        if (_shown is DocumentSession session && _sessions.TryGetValue(session, out var entry))
        {
            return entry;
        }

        return EmptyEntry();
    }

    private Entry EmptyEntry()
    {
        return _empty ?? throw new InvalidOperationException("The navigation list is not attached.");
    }

    private static bool Matches(DocumentSession session, PageThumbnail[] ordered)
    {
        if (ordered.Length != session.PageCount)
        {
            return false;
        }

        for (var index = 0; index < ordered.Length; index++)
        {
            if (ordered[index].Identity != session.IdentityAt(index) || ordered[index].Number != index + FirstPage)
            {
                return false;
            }
        }

        return true;
    }

    private static int Slot(int identity)
    {
        return identity - FirstPage;
    }

    private static PageThumbnail CreateThumb(DocumentSession session, int identity)
    {
        var thumb = new PageThumbnail(identity);
        if (session.Thumbnails.TryGet(identity, out var image))
        {
            thumb.Apply(image);
        }

        return thumb;
    }

    private sealed class Entry
    {
        public ListBox List { get; set; } = null!;

        public TreeView Tree { get; set; } = null!;

        public PageThumbnail[] Thumbs { get; set; } = [];

        public PageThumbnail[] Ordered { get; set; } = [];

        public TreeViewItem[] Bookmarks { get; set; } = [];

        public IReadOnlyList<PdfBookmark>? BookmarkSource { get; set; }

        public EventHandler<ThumbnailReadyEventArgs>? Ready { get; set; }
    }
}
