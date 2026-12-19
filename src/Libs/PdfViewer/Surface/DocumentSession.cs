using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace PdfViewer;

internal sealed class DocumentSession : IDisposable
{
    private const int KeepSurfaces = 8;

    private readonly Dictionary<int, PageSurface> _pages = [];
    private readonly Dictionary<int, ImageSource> _thumbs = [];
    private readonly Dictionary<int, List<IMarkup>> _pending = [];
    private readonly Dictionary<int, Size> _sizes = [];
    private readonly Dictionary<int, int> _holds = [];
    private readonly Dictionary<int, long> _used = [];
    private readonly Dictionary<int, Task> _rendering = [];
    private readonly Dictionary<int, CancellationTokenSource> _cancel = [];
    private readonly MarkupLayer _markup = new();
    private readonly VectorPage _vector = new();
    private readonly StaScheduler _sta = new();
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private string? _path;
    private int _pageCount;
    private long _clock;
    private bool _disposed;

    public string? Path => _path;

    public int PageCount => _pageCount;

    public IReadOnlyDictionary<int, PageSurface> Pages => _pages;

    public IReadOnlyList<PdfBookmark> Bookmarks { get; private set; } = [];

    public MarkupLayer Markup => _markup;

    internal int FragmentReads => _vector.FragmentReads;

    public async Task<IReadOnlyList<PageFragment>> FragmentsAsync(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_path is null || page < 1 || page > _pageCount)
        {
            return [];
        }

        var fragments = await OnSta(() => _vector.Fragments(page)).ConfigureAwait(true);
        await OnUi(() => { }).ConfigureAwait(true);
        return fragments;
    }

    public Size PageSize(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_sizes.TryGetValue(page, out var size))
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        return size;
    }

    public async Task<ImageSource?> ThumbnailAsync(int page, double width, double height, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_path is null || page < 1 || page > _pageCount || width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (_thumbs.TryGetValue(page, out var cached))
        {
            return cached;
        }

        Drawing? rendered = null;
        if (_pages.TryGetValue(page, out var surface) && surface.IsRendered)
        {
            rendered = surface.Content;
        }

        var thumb = await OnSta(
            () =>
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return null;
                }

                Drawing drawing;
                if (rendered is not null)
                {
                    drawing = rendered;
                }
                else
                {
                    var pdfPage = _vector.Document.GetPage(page - 1) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
                    var geometry = pdfPage.GetGeometry(VectorPage.DipScale);
                    var scale = Math.Min(width / geometry.PixelWidth, height / geometry.PixelHeight);
                    drawing = PageSurface.RenderDrawing(pdfPage, VectorPage.DipScale * scale);
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    return null;
                }

                return PageThumb.FromDrawing(drawing, width, height);
            }).ConfigureAwait(true);

        ImageSource? stored = null;
        await OnUi(() =>
        {
            if (thumb is null || cancellationToken.IsCancellationRequested)
            {
                stored = _thumbs.TryGetValue(page, out cached) ? cached : null;
                return;
            }

            if (_thumbs.TryGetValue(page, out cached))
            {
                stored = cached;
                return;
            }

            _thumbs.Add(page, thumb);
            stored = thumb;
        }).ConfigureAwait(true);
        return stored;
    }

    public PageSurface Page(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (page < 1 || page > _pageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (!_pages.TryGetValue(page, out var surface))
        {
            surface = page == 1 ? new PageSurface(_markup) : new PageSurface();
            _pages.Add(page, surface);
            ApplyPending(page, surface);
        }

        Touch(page);
        return surface;
    }

    public async Task LoadAsync(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        CancelRenders();
        _pages.Clear();
        _thumbs.Clear();
        _pending.Clear();
        _sizes.Clear();
        _holds.Clear();
        _used.Clear();
        _rendering.Clear();
        _markup.Clear();
        Bookmarks = [];
        _path = null;
        _pageCount = 0;

        var opened = await OnSta(() =>
        {
            var pdf = File.ReadAllBytes(path);
            _vector.Open(pdf);
            var count = _vector.Document.PageCount;
            var bookmarks = PdfOutline.Read(_vector.Document);
            var markups = SurfaceMarkupFile.Read(pdf);
            var sizes = new Dictionary<int, Size>();
            for (var page = 1; page <= count; page++)
            {
                var pdfPage = _vector.Document.GetPage(page - 1) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
                var geometry = pdfPage.GetGeometry(VectorPage.DipScale);
                sizes[page] = new Size(geometry.PixelWidth, geometry.PixelHeight);
            }

            return (count, bookmarks, markups, sizes);
        }).ConfigureAwait(true);

        await OnUi(() =>
        {
            _path = path;
            _pageCount = opened.count;
            Bookmarks = opened.bookmarks;
            foreach (var pair in opened.sizes)
            {
                _sizes[pair.Key] = pair.Value;
            }

            Place(opened.markups);
        }).ConfigureAwait(true);
        if (opened.count > 0)
        {
            await EnsureRenderedAsync(1).ConfigureAwait(true);
        }
    }

    public async Task EnsureRenderedAsync(int page, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (page < 1 || page > _pageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        PageSurface? surface = null;
        Task? inflight = null;
        await OnUi(() =>
        {
            surface = Page(page);
            if (!surface.IsRendered)
            {
                _rendering.TryGetValue(page, out inflight);
            }
        }).ConfigureAwait(true);

        if (surface!.IsRendered)
        {
            return;
        }

        if (inflight is not null)
        {
            await inflight.ConfigureAwait(true);
            await OnUi(() => surface = Page(page)).ConfigureAwait(true);
            if (surface!.IsRendered || cancellationToken.IsCancellationRequested)
            {
                return;
            }
        }

        Task? render = null;
        await OnUi(() =>
        {
            var cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _cancel[page] = cancel;
            render = RenderAsync(page, surface!, cancel.Token);
            _rendering[page] = render;
        }).ConfigureAwait(true);
        await render!.ConfigureAwait(true);
    }

    public void Abandon(int page)
    {
        if (_holds.ContainsKey(page))
        {
            return;
        }

        if (_cancel.TryGetValue(page, out var cancel))
        {
            cancel.Cancel();
        }
    }

    public void Hold(int page)
    {
        if (page < 1)
        {
            return;
        }

        _holds.TryGetValue(page, out var count);
        _holds[page] = count + 1;
        Touch(page);
    }

    public void Drop(int page)
    {
        if (!_holds.TryGetValue(page, out var count))
        {
            return;
        }

        if (count <= 1)
        {
            _holds.Remove(page);
        }
        else
        {
            _holds[page] = count - 1;
        }

        Trim();
    }

    public async Task SaveAsync()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (string.IsNullOrWhiteSpace(_path))
        {
            return;
        }

        var path = _path;
        var bookmarks = Bookmarks;
        var captured = Capture();
        await OnSta(() =>
        {
            var written = SurfaceMarkupFile.Write(PdfOutlineWriter.Write(File.ReadAllBytes(path), bookmarks), captured);
            File.WriteAllBytes(path, written);
            _vector.Open(written);
            return 0;
        }).ConfigureAwait(true);
        await OnUi(() => { }).ConfigureAwait(true);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        CancelRenders();
        _pages.Clear();
        _thumbs.Clear();
        _pending.Clear();
        _sizes.Clear();
        _holds.Clear();
        _used.Clear();
        _rendering.Clear();
        Bookmarks = [];
        _path = null;
        _pageCount = 0;
        _sta.Run(() =>
        {
            _vector.Dispose();
            return 0;
        }, CancellationToken.None);
        _sta.Dispose();
    }

    private async Task RenderAsync(int page, PageSurface surface, CancellationToken cancellationToken)
    {
        try
        {
            var drawing = await OnSta(
                () =>
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return null;
                    }

                    var pdfPage = _vector.Document.GetPage(page - 1) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
                    return surface.RenderDrawing(pdfPage);
                }).ConfigureAwait(true);

            if (drawing is null)
            {
                return;
            }

            if (cancellationToken.IsCancellationRequested || _disposed)
            {
                return;
            }

            await OnUi(() =>
            {
                if (cancellationToken.IsCancellationRequested || _disposed || !_pages.TryGetValue(page, out var current) || !ReferenceEquals(current, surface))
                {
                    return;
                }

                surface.Apply(drawing);
                Touch(page);
                Trim();
            }).ConfigureAwait(true);
        }
        finally
        {
            _rendering.Remove(page);
            if (_cancel.Remove(page, out var cancel))
            {
                cancel.Dispose();
            }
        }
    }

    private Task<T> OnSta<T>(Func<T> work, CancellationToken cancellationToken = default)
    {
        return _sta.Run(work, cancellationToken);
    }

    private Task OnUi(Action work)
    {
        if (_dispatcher.CheckAccess())
        {
            work();
            return Task.CompletedTask;
        }

        return _dispatcher.InvokeAsync(work).Task;
    }

    private void CancelRenders()
    {
        foreach (var cancel in _cancel.Values)
        {
            cancel.Cancel();
            cancel.Dispose();
        }

        _cancel.Clear();
        _rendering.Clear();
    }

    private void Touch(int page)
    {
        _clock++;
        _used[page] = _clock;
    }

    private void Trim()
    {
        if (_pages.Count <= KeepSurfaces)
        {
            return;
        }

        var candidates = new List<int>();
        foreach (var pair in _pages)
        {
            if (_holds.ContainsKey(pair.Key) || _rendering.ContainsKey(pair.Key) || !pair.Value.IsRendered)
            {
                continue;
            }

            candidates.Add(pair.Key);
        }

        candidates.Sort((left, right) => _used.GetValueOrDefault(left).CompareTo(_used.GetValueOrDefault(right)));
        foreach (var page in candidates)
        {
            if (_pages.Count <= KeepSurfaces)
            {
                return;
            }

            Release(page);
        }
    }

    private void Release(int page)
    {
        if (!_pages.TryGetValue(page, out var surface))
        {
            return;
        }

        if (page != 1)
        {
            Stash(page, surface);
        }

        _pages.Remove(page);
        _used.Remove(page);
    }

    private void Stash(int page, PageSurface surface)
    {
        if (surface.Layer.Items.Count == 0)
        {
            _pending.Remove(page);
            return;
        }

        var items = new List<IMarkup>(surface.Layer.Items);
        _pending[page] = items;
    }

    private List<PlacedSurfaceMarkup> Capture()
    {
        var markups = new List<PlacedSurfaceMarkup>();
        for (var page = 1; page <= _pageCount; page++)
        {
            if (_pages.TryGetValue(page, out var surface))
            {
                foreach (var item in surface.Layer.Items)
                {
                    markups.Add(new PlacedSurfaceMarkup(page, item));
                }

                continue;
            }

            if (!_pending.TryGetValue(page, out var pending))
            {
                continue;
            }

            foreach (var item in pending)
            {
                markups.Add(new PlacedSurfaceMarkup(page, item));
            }
        }

        return markups;
    }

    private void Place(IReadOnlyList<PlacedSurfaceMarkup> markups)
    {
        foreach (var placed in markups)
        {
            if (placed.Page > _pageCount)
            {
                throw new InvalidDataException("The saved markup is invalid.");
            }
        }

        foreach (var placed in markups)
        {
            if (!_pending.TryGetValue(placed.Page, out var items))
            {
                items = [];
                _pending.Add(placed.Page, items);
            }

            items.Add(placed.Markup);
        }
    }

    private void ApplyPending(int page, PageSurface surface)
    {
        if (!_pending.TryGetValue(page, out var items))
        {
            return;
        }

        foreach (var item in items)
        {
            surface.Layer.Add(item);
        }

        surface.Layer.Rebuild();
        _pending.Remove(page);
    }
}
