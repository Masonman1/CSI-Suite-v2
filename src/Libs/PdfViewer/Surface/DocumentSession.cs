using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Common.Core;
using Common.UI;

namespace PdfViewer;

internal sealed class DocumentSession : IDisposable, INotifyPropertyChanged
{
    private const int KeepSurfaces = 8;
    private const double LetterWidth = 816;
    private const double LetterHeight = 1056;
    private const double LetterSizeTolerance = 1;

    private readonly Dictionary<int, PageSurface> _pages = [];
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
    private readonly ThumbnailQueue _thumbnails = new(Dispatcher.CurrentDispatcher);
    private readonly PageOrder _order = new();
    private readonly Dictionary<MarkupLayer, EventHandler> _watched = [];
    private PdfMemDocument? _bitmap;
    private string? _path;
    private string? _title;
    private byte[]? _pdf;
    private int _pageCount;
    private long _clock;
    private bool _placed;
    private bool _disposed;
    private bool _dirty;
    private bool _vectorMode;
#if DEBUG
    internal Action<string, double>? StepSink;
#endif

    public string? Path => _path;

    internal bool HasPath => !string.IsNullOrWhiteSpace(_path);

    internal byte[] RequirePdf()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _pdf ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
    }

    internal void AssignPath(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
        _title = null;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
    }

    internal void AssignTitle(string title)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        _title = title.Trim();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
    }

    internal byte[] Extract(IReadOnlyList<int> visualPages)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(visualPages);
        var identities = new int[visualPages.Count];
        for (var index = 0; index < visualPages.Count; index++)
        {
            identities[index] = _order.IdentityAt(visualPages[index] - 1);
        }

        var bookmarks = BookmarkDestinations.Subset(Bookmarks, visualPages);
        return ComposePages(RequirePdf(), identities, bookmarks, ExtractMarkups(identities));
    }

    public string Title
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_title))
            {
                return _title;
            }

            if (string.IsNullOrWhiteSpace(_path))
            {
                return "Document";
            }

            var name = System.IO.Path.GetFileName(_path);
            return string.IsNullOrWhiteSpace(name) ? "Document" : name;
        }
    }

    public int PageCount => _pageCount;

    internal bool VectorMode => _vectorMode;

    public bool IsDirty => _dirty;

    public event PropertyChangedEventHandler? PropertyChanged;

    internal event Action<int>? MarkupChanged;

    internal event Action<IReadOnlyDictionary<int, int>>? FileOrderRebound;

    public int IdentityAt(int index)
    {
        return _order.IdentityAt(index);
    }

    public int IndexOf(int identity)
    {
        return _order.IndexOf(identity);
    }

    public bool TryStep(int identity, int delta, out int next)
    {
        return _order.TryStep(identity, delta, out next);
    }

    public bool MovePage(int sourceIndex, int insertionIndex)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var previous = Identities();
        if (!_order.Move(sourceIndex, insertionIndex))
        {
            return false;
        }

        Bookmarks = BookmarkDestinations.Remap(Bookmarks, previous, _order);
        MarkDirty();
        return true;
    }

    public async Task<bool> InsertPagesAsync(string path, int insertionIndex)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (insertionIndex < 0 || insertionIndex > _pageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(insertionIndex));
        }

        var current = _pdf;
        if (current is null)
        {
            return false;
        }

        var imported = await OnSta(() =>
        {
            var source = File.ReadAllBytes(path);
            var count = PdfPageImport.PageCount(source);
            if (count <= 0)
            {
                return (merged: (byte[]?)null, count: 0, bookmarks: (IReadOnlyList<PdfBookmark>)[]);
            }

            return (merged: PdfPageImport.Append(current, source), count, bookmarks: PdfPageImport.Bookmarks(source));
        }).ConfigureAwait(true);

        if (imported.merged is null || imported.count <= 0)
        {
            return false;
        }

        await OnUi(() =>
        {
            if (_disposed)
            {
                return;
            }

            _pdf = imported.merged;
            _vector.Open(imported.merged);
            _order.Insert(insertionIndex, imported.count);
            _pageCount += imported.count;
            Bookmarks = BookmarkDestinations.Insert(Bookmarks, imported.bookmarks, insertionIndex, imported.count);
            _thumbnails.Continue(imported.merged, _pageCount);
            MarkDirty();
        }).ConfigureAwait(true);
        var merged = imported.merged;
        await OnSta(() =>
        {
            if (_disposed)
            {
                return 0;
            }

            PageBitmap.CloseOwned(_bitmap);
            _bitmap = PageBitmap.OpenOwned(merged, _vectorMode ? 0 : 1);
            return 0;
        }).ConfigureAwait(true);
        return true;
    }

    public IReadOnlyDictionary<int, PageSurface> Pages => _pages;

    public IReadOnlyList<PdfBookmark> Bookmarks { get; private set; } = [];

    public MarkupLayer Markup => _markup;

    public ThumbnailQueue Thumbnails => _thumbnails;

    internal int FragmentReads => _vector.FragmentReads;

    public async Task<IReadOnlyList<PageFragment>> FragmentsAsync(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_pdf is null || page < 1 || page > _pageCount)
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

    public bool TryPageSize(int page, out Size size)
    {
#if DEBUG
        var clock = StepSink is null ? null : Stopwatch.StartNew();
#endif
        if (_disposed)
        {
            size = default;
#if DEBUG
            ReportStep(clock, "size lookup");
#endif
            return false;
        }

        var found = _sizes.TryGetValue(page, out size);
#if DEBUG
        ReportStep(clock, "size lookup");
#endif
        return found;
    }

    public async Task EnsureSizeAsync(int page, CancellationToken cancellationToken = default)
    {
#if DEBUG
        var clock = StepSink is null ? null : Stopwatch.StartNew();
#endif
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (page < 1 || page > _pageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        var missing = false;
        await OnUi(() => missing = !_sizes.ContainsKey(page)).ConfigureAwait(true);
        if (!missing || cancellationToken.IsCancellationRequested)
        {
#if DEBUG
            ReportStep(clock, "EnsureSizeAsync");
#endif
            return;
        }

        await MeasureSizeAsync(page, cancellationToken).ConfigureAwait(true);
#if DEBUG
        ReportStep(clock, "EnsureSizeAsync");
#endif
    }

    private async Task MeasureSizeAsync(int page, CancellationToken cancellationToken)
    {
        byte[]? pdf = null;
        await OnUi(() => pdf = _pdf).ConfigureAwait(true);
        if (pdf is null)
        {
            throw new InvalidOperationException(PdfPageRenderer.NoDocument);
        }

        var measured = await Task.Run(
            () => VectorPage.MeasureSize(pdf, page, cancellationToken),
            cancellationToken).ConfigureAwait(true);

        await OnUi(() =>
        {
            if (_disposed)
            {
                return;
            }

            _sizes[page] = measured;
        }).ConfigureAwait(true);
    }

    public async Task<PageClipImage> EnsureClipAsync(int page, Rect clip, double dpi, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (page < 1 || page > _pageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        var pdf = _pdf ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
        await EnsureSizeAsync(page, cancellationToken).ConfigureAwait(true);
        var rendered = await OnSta(
            () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var document = _bitmap ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
                return PageBitmap.RenderClip(document, page, dpi, clip);
            },
            cancellationToken).ConfigureAwait(true);
        await OnUi(() => { }).ConfigureAwait(true);
        return new PageClipImage(page, rendered.Image, rendered.Clip);
    }

    internal async Task<PageClipImage?> EnsureContinuousPageAsync(int page, Rect clip, double dpi, CancellationToken cancellationToken = default)
    {
        if (_vectorMode)
        {
            await EnsureRenderedAsync(page, cancellationToken).ConfigureAwait(true);
            return null;
        }

        return await EnsureClipAsync(page, clip, dpi, cancellationToken).ConfigureAwait(true);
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
            Watch(surface.Layer, page);
            _pages.Add(page, surface);
            ApplyPending(page, surface);
        }

        if (!surface.IsRendered && _sizes.TryGetValue(page, out var size))
        {
            surface.UseSize(size);
        }

        Touch(page);
        return surface;
    }

    public async Task LoadAsync(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        await LoadCoreAsync(File.ReadAllBytes(path), path).ConfigureAwait(true);
    }

    public async Task LoadBytesAsync(byte[] pdf)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(pdf);
        await LoadCoreAsync(pdf, path: null).ConfigureAwait(true);
    }

    private async Task LoadCoreAsync(byte[] pdf, string? path)
    {
        ClearLivePages();
        _order.Clear();
        Bookmarks = [];
        _path = null;
        _title = null;
        _pdf = null;
        _pageCount = 0;
        _vectorMode = false;
        ClearDirty();

        var opened = await OnSta(() =>
        {
            PageBitmap.CloseOwned(_bitmap);
            _bitmap = null;
            _vector.Open(pdf);
            var count = _vector.Document.PageCount;
            var bookmarks = PdfOutline.Read(_vector.Document);
            var markups = SurfaceMarkupFile.Read(pdf);
            Size first = default;
            if (count > 0)
            {
                var pdfPage = _vector.Document.GetPage(0) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
                first = VectorPage.SizeOf(pdfPage);
#if DEBUG
                var bitmapClock = StepSink is null ? null : Stopwatch.StartNew();
#endif
                _bitmap = PageBitmap.OpenOwned(pdf, IsLetter(first) ? 0 : 1);
#if DEBUG
                ReportStep(bitmapClock, "Load PdfMemDocument.Open + FPDF_LoadPage");
#endif
            }

            if (_disposed)
            {
                PageBitmap.CloseOwned(_bitmap);
                _bitmap = null;
            }

            return (pdf, count, bookmarks, markups, first);
        }).ConfigureAwait(true);

        await OnUi(() =>
        {
            if (_disposed)
            {
                return;
            }

            _path = path;
            BindFileOrder(
                opened.pdf,
                opened.count,
                opened.bookmarks,
                opened.markups,
                opened.first,
                opened.count > 0 && IsLetter(opened.first));
        }).ConfigureAwait(true);
    }

    internal void ToggleVectorMode()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _vectorMode = !_vectorMode;
        CancelRenders();
        foreach (var surface in _pages.Values)
        {
            surface.Abandon();
        }
    }

    public async Task EnsureRenderedAsync(int page, CancellationToken cancellationToken = default)
    {
#if DEBUG
        var clock = StepSink is null ? null : Stopwatch.StartNew();
#endif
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
            if (!IsCurrent(surface))
            {
                _rendering.TryGetValue(page, out inflight);
            }
        }).ConfigureAwait(true);
#if DEBUG
        ReportStep(clock, "EnsureRenderedAsync page lookup");
#endif

        if (IsCurrent(surface!))
        {
            return;
        }

        if (inflight is not null)
        {
            await inflight.ConfigureAwait(true);
            await OnUi(() => surface = Page(page)).ConfigureAwait(true);
            if (IsCurrent(surface!) || cancellationToken.IsCancellationRequested)
            {
                return;
            }
        }

        Task? render = null;
#if DEBUG
        clock = StepSink is null ? null : Stopwatch.StartNew();
#endif
        await OnUi(() =>
        {
            var cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _cancel[page] = cancel;
            render = RenderAsync(page, surface!, cancel);
            _rendering[page] = render;
        }).ConfigureAwait(true);
#if DEBUG
        ReportStep(clock, "EnsureRenderedAsync start render");
#endif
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

        if (_pages.TryGetValue(page, out var surface) && !surface.IsRendered)
        {
            surface.Abandon();
            Release(page);
        }

        Trim();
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
    }

    public async Task SaveAsync()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (string.IsNullOrWhiteSpace(_path))
        {
            return;
        }

        var path = _path;
        var pdf = _pdf;
        if (pdf is null)
        {
            return;
        }

        var identities = Identities();
        var reordered = !IsFileOrder(identities);
        var bookmarks = reordered ? Bookmarks : BookmarkDestinations.PdfPages(Bookmarks, _order);
        var captured = reordered ? ExtractMarkups(identities) : Capture();
        var written = await OnSta(() =>
        {
            var saved = reordered
                ? ComposePages(pdf, identities, bookmarks, captured)
                : WriteOutlineAndMarkup(pdf, bookmarks, captured);
            File.WriteAllBytes(path, saved);
            _vector.Open(saved);
            PageBitmap.CloseOwned(_bitmap);
            Size first = default;
            if (_pageCount > 0)
            {
                var pdfPage = _vector.Document.GetPage(0) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
                first = VectorPage.SizeOf(pdfPage);
            }

            _bitmap = PageBitmap.OpenOwned(saved, _vectorMode ? 0 : 1);
            return (saved, first);
        }).ConfigureAwait(true);
        await OnUi(() =>
        {
            if (_disposed)
            {
                return;
            }

            if (reordered)
            {
                var rebound = IdentityMap(identities);
                BindFileOrder(written.saved, _pageCount, Bookmarks, captured, written.first, _vectorMode);
                FileOrderRebound?.Invoke(rebound);
            }
            else
            {
                _pdf = written.saved;
            }

            ClearDirty();
        }).ConfigureAwait(true);
    }

    internal void SetBookmarks(IReadOnlyList<PdfBookmark> bookmarks)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(bookmarks);
        Bookmarks = bookmarks;
        MarkDirty();
    }

    private void MarkDirty()
    {
        if (_disposed || _dirty)
        {
            return;
        }

        _dirty = true;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDirty)));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _thumbnails.Dispose();
        CancelRenders();
        _pages.Clear();
        _pending.Clear();
        _sizes.Clear();
        _holds.Clear();
        _used.Clear();
        _rendering.Clear();
        _order.Clear();
        Bookmarks = [];
        _path = null;
        _title = null;
        _pdf = null;
        _pageCount = 0;
        _vectorMode = false;
        foreach (var pair in _watched)
        {
            pair.Key.Changed -= pair.Value;
        }

        _watched.Clear();
        ClearDirty();
        var closed = _sta.Run(() =>
        {
            PageBitmap.CloseOwned(_bitmap);
            _bitmap = null;
            _vector.Dispose();
            return 0;
        }, CancellationToken.None);
        DiscardedTaskFault.Observe(closed, _dispatcher, null);
        _sta.Dispose();
    }

    private async Task RenderAsync(int page, PageSurface surface, CancellationTokenSource cancel)
    {
        try
        {
            if (_vectorMode)
            {
                await RenderVectorAsync(page, surface, cancel.Token).ConfigureAwait(true);
            }
            else
            {
                await RenderBitmapAsync(page, surface, cancel.Token).ConfigureAwait(true);
            }
        }
        finally
        {
            if (_cancel.TryGetValue(page, out var current) && ReferenceEquals(current, cancel))
            {
                _rendering.Remove(page);
                _cancel.Remove(page);
            }

            cancel.Dispose();
        }
    }

    private static bool IsLetter(Size size)
    {
        return Math.Abs(size.Width - LetterWidth) <= LetterSizeTolerance
            && Math.Abs(size.Height - LetterHeight) <= LetterSizeTolerance;
    }

    private async Task RenderVectorAsync(int page, PageSurface surface, CancellationToken cancellationToken)
    {
        var scale = VectorPage.DipScale;
        var rendered = await OnSta(
            () =>
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return ((Drawing?)null, default(Size), scale);
                }

                var pdfPage = _vector.Document.GetPage(page - 1) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
                return (PageSurface.RenderDrawing(pdfPage, scale), VectorPage.SizeOf(pdfPage), scale);
            }).ConfigureAwait(true);

        if (rendered.Item1 is null)
        {
            return;
        }

        if (cancellationToken.IsCancellationRequested || _disposed)
        {
            return;
        }

        await OnUi(() =>
        {
            if (cancellationToken.IsCancellationRequested || _disposed || !_pages.TryGetValue(page, out var current) || !ReferenceEquals(current, surface) || surface.IsRendered)
            {
                return;
            }

            _sizes[page] = rendered.Item2;
            surface.Apply(rendered.Item1, rendered.Item3, rendered.Item2);
            Touch(page);
            Trim();
        }).ConfigureAwait(true);
    }

    private async Task RenderBitmapAsync(int page, PageSurface surface, CancellationToken cancellationToken)
    {
        var pdf = _pdf;
        if (pdf is null)
        {
            return;
        }

        var dpi = PdfViewer.BitmapDpi.Default;
#if DEBUG
        var sink = StepSink;
        var queued = sink is null ? null : Stopwatch.StartNew();
#endif
        var rendered = await OnSta(
            () =>
            {
#if DEBUG
                if (queued is not null)
                {
                    queued.Stop();
                    sink!("StaScheduler queue", queued.Elapsed.TotalMilliseconds);
                    queued.Restart();
                }
#endif
                if (cancellationToken.IsCancellationRequested)
                {
                    return ((BitmapSource?)null, default(Size), dpi);
                }

                var document = _bitmap ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
                var bitmap = PageBitmap.Render(document, page, dpi);
#if DEBUG
                if (queued is not null)
                {
                    queued.Restart();
                }
#endif
                return (bitmap.Image, bitmap.Size, dpi);
            },
            cancellationToken).ConfigureAwait(true);

#if DEBUG
        if (queued is not null)
        {
            queued.Stop();
            sink!("StaScheduler complete", queued.Elapsed.TotalMilliseconds);
        }
#endif
        if (rendered.Item1 is null || cancellationToken.IsCancellationRequested || _disposed)
        {
            return;
        }

#if DEBUG
        var clock = StepSink is null ? null : Stopwatch.StartNew();
#endif
        await OnUi(() =>
        {
#if DEBUG
            if (clock is not null)
            {
                clock.Stop();
                StepSink?.Invoke("UI dispatcher wait", clock.Elapsed.TotalMilliseconds);
                clock.Restart();
            }
#endif
            if (cancellationToken.IsCancellationRequested || _disposed || !_pages.TryGetValue(page, out var current) || !ReferenceEquals(current, surface))
            {
                return;
            }

            var image = new ImageDrawing(rendered.Item1, new Rect(rendered.Item2));
            if (image.CanFreeze)
            {
                image.Freeze();
            }

            _sizes[page] = rendered.Item2;
#if DEBUG
            if (clock is not null)
            {
                clock.Stop();
                StepSink?.Invoke("ImageDrawing + size cache", clock.Elapsed.TotalMilliseconds);
                clock.Restart();
            }
#endif
            surface.Apply(image, VectorPage.DipScale, rendered.Item2, rendered.Item3);
#if DEBUG
            if (clock is not null)
            {
                clock.Stop();
                StepSink?.Invoke("PageSurface.Apply", clock.Elapsed.TotalMilliseconds);
                clock.Restart();
            }
#endif
            Touch(page);
            Trim();
#if DEBUG
            if (clock is not null)
            {
                clock.Stop();
                StepSink?.Invoke("Touch + Trim", clock.Elapsed.TotalMilliseconds);
            }
#endif
        }).ConfigureAwait(true);
    }

#if DEBUG
    private void ReportStep(Stopwatch? clock, string step)
    {
        if (clock is null)
        {
            return;
        }

        clock.Stop();
        StepSink?.Invoke(step, clock.Elapsed.TotalMilliseconds);
    }
#endif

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
        foreach (var render in _rendering.Values)
        {
            DiscardedTaskFault.Observe(render, _dispatcher, null);
        }

        foreach (var cancel in _cancel.Values)
        {
            cancel.Cancel();
        }

        _cancel.Clear();
        _rendering.Clear();
    }

    private int[] Identities()
    {
        var identities = new int[_pageCount];
        for (var index = 0; index < _pageCount; index++)
        {
            identities[index] = _order.IdentityAt(index);
        }

        return identities;
    }

    private static bool IsFileOrder(int[] identities)
    {
        for (var index = 0; index < identities.Length; index++)
        {
            if (identities[index] != index + 1)
            {
                return false;
            }
        }

        return true;
    }

    private static Dictionary<int, int> IdentityMap(int[] identities)
    {
        var map = new Dictionary<int, int>(identities.Length);
        for (var index = 0; index < identities.Length; index++)
        {
            map[identities[index]] = index + 1;
        }

        return map;
    }

    private static byte[] ComposePages(
        byte[] pdf,
        IReadOnlyList<int> identities,
        IReadOnlyList<PdfBookmark> bookmarks,
        IReadOnlyList<PlacedSurfaceMarkup> markups)
    {
        return WriteOutlineAndMarkup(PdfPageImport.Copy(pdf, identities), bookmarks, markups);
    }

    private void ClearLivePages()
    {
        _thumbnails.Cancel();
        CancelRenders();
        foreach (var pair in _watched)
        {
            pair.Key.Changed -= pair.Value;
        }

        _watched.Clear();
        _pages.Clear();
        _pending.Clear();
        _sizes.Clear();
        _holds.Clear();
        _used.Clear();
        _rendering.Clear();
        _markup.Clear();
    }

    private void BindFileOrder(
        byte[] pdf,
        int count,
        IReadOnlyList<PdfBookmark> bookmarks,
        IReadOnlyList<PlacedSurfaceMarkup> markups,
        Size first,
        bool vectorMode)
    {
        ClearLivePages();
        _pdf = pdf;
        _pageCount = count;
        _order.Reset(count);
        Bookmarks = bookmarks;
        if (count > 0)
        {
            _sizes[1] = first;
            _vectorMode = vectorMode;
        }

        Place(markups);
        if (count > 0)
        {
#if DEBUG
            var thumbClock = StepSink is null ? null : Stopwatch.StartNew();
#endif
            _thumbnails.Start(pdf, count);
#if DEBUG
            ReportStep(thumbClock, "ThumbnailQueue.Start");
#endif
        }
    }

    private bool IsCurrent(PageSurface surface)
    {
        return surface.IsRendered;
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
        var document = _bitmap;
        if (document is null)
        {
            return;
        }

        var closed = _sta.Run(() =>
        {
            PageBitmap.CloseCachedPage(document, page);
            return 0;
        }, CancellationToken.None);
        DiscardedTaskFault.Observe(closed, _dispatcher, null);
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

    private List<PlacedSurfaceMarkup> ExtractMarkups(IReadOnlyList<int> identities)
    {
        var captured = Capture();
        var kept = new List<PlacedSurfaceMarkup>();
        foreach (var placed in captured)
        {
            var extracted = -1;
            for (var index = 0; index < identities.Count; index++)
            {
                if (identities[index] == placed.Page)
                {
                    extracted = index;
                    break;
                }
            }

            if (extracted < 0)
            {
                continue;
            }

            kept.Add(new PlacedSurfaceMarkup(extracted + 1, placed.Markup));
        }

        return kept;
    }

    private static byte[] WriteOutlineAndMarkup(
        byte[] pdf,
        IReadOnlyList<PdfBookmark> bookmarks,
        IReadOnlyList<PlacedSurfaceMarkup> markups)
    {
        return SurfaceMarkupFile.Write(PdfOutlineWriter.Write(pdf, bookmarks), markups);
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

        _placed = true;
        try
        {
            foreach (var item in items)
            {
                surface.Layer.Add(item);
            }

            surface.Layer.Rebuild();
            _pending.Remove(page);
        }
        finally
        {
            _placed = false;
        }
    }

    private void Watch(MarkupLayer layer, int page)
    {
        if (_watched.ContainsKey(layer))
        {
            return;
        }

        EventHandler handler = (_, _) => OnMarkupChanged(page);
        _watched.Add(layer, handler);
        layer.Changed += handler;
    }

    private void OnMarkupChanged(int page)
    {
        if (_placed)
        {
            return;
        }

        MarkDirty();
        MarkupChanged?.Invoke(page);
    }

    private void ClearDirty()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDirty)));
    }
}
