using System.Windows;
using System.Windows.Controls;

namespace PdfViewer;

internal sealed class PageRenderReady
{
    private enum Kind
    {
        None,
        Base,
        Clip,
        Cached,
    }

    private readonly PageRasterCache _cache = new();
    private Kind _kind;
    private PdfPageImage _image;
    private Size _pageSize;
    private Rect _clip;
    private double _zoom;
    private int _page;
    private double _viewZoom;
    private PageRaster _cached;

    public int BasedPage { get; private set; }

    public void Reset()
    {
        BasedPage = 0;
        _kind = Kind.None;
        _cached = default;
        _cache.Clear();
    }

    public void ClearBase()
    {
        BasedPage = 0;
    }

    public void Hold(int page)
    {
        BasedPage = page;
        _kind = Kind.None;
    }

    public void StoreBase(PdfPageImage image, Size pageSize, double zoom, int page)
    {
        _kind = Kind.Base;
        _image = image;
        _pageSize = pageSize;
        _zoom = zoom;
        _page = page;
    }

    public bool TryApply(
        int currentPage,
        double viewZoom,
        bool paintPending,
        Image target,
        PageImageScale scale,
        PageDetailRender detail,
        Size viewport,
        Point offset,
        Action refreshBase,
        Action<int, double> sharpen)
    {
        if (_kind == Kind.None)
        {
            return false;
        }

        var kind = _kind;
        var image = _image;
        var pageSize = _pageSize;
        var clip = _clip;
        var zoom = _zoom;
        var page = _page;
        var readyViewZoom = _viewZoom;
        var cached = _cached;
        _kind = Kind.None;
        _cached = default;
        if (page != currentPage || currentPage < 1)
        {
            return false;
        }

        if (kind == Kind.Base)
        {
            scale.Show(target, image, pageSize, zoom, viewZoom);
            BasedPage = page;
            refreshBase();
            Arm(currentPage, viewZoom, paintPending, scale, detail, viewport, offset, sharpen);
            return true;
        }

        if (kind == Kind.Cached)
        {
            var bitmap = cached.Bitmap;
            var visible = scale.ViewportClip(scale.PageSize, viewport, offset, viewZoom);
            if (bitmap is null
                || readyViewZoom != viewZoom
                || scale.RenderedZoom <= 0
                || visible.IsEmpty
                || !cached.Clip.IntersectsWith(visible))
            {
                Arm(currentPage, viewZoom, paintPending, scale, detail, viewport, offset, sharpen);
                return true;
            }

            scale.Place(target, bitmap, cached.Clip, cached.Zoom);
            Arm(currentPage, viewZoom, paintPending, scale, detail, viewport, offset, sharpen);
            return true;
        }

        var shown = scale.ViewportClip(scale.PageSize, viewport, offset, viewZoom);
        if (readyViewZoom != viewZoom || scale.RenderedZoom <= 0 || shown.IsEmpty || !clip.IntersectsWith(shown))
        {
            Arm(currentPage, viewZoom, paintPending, scale, detail, viewport, offset, sharpen);
            return true;
        }

        var sharp = scale.Composite(target, image, clip, zoom);
        _cache.Store(page, zoom, new PageRaster(sharp, clip, zoom));
        Arm(currentPage, viewZoom, paintPending, scale, detail, viewport, offset, sharpen);
        return true;
    }

    public void Arm(
        int page,
        double viewZoom,
        bool paintPending,
        PageImageScale scale,
        PageDetailRender detail,
        Size viewport,
        Point offset,
        Action<int, double> sharpen)
    {
        if (BasedPage != page)
        {
            scale.Cancel();
            return;
        }

        detail.Cancel();
        var visible = scale.ViewportClip(scale.PageSize, viewport, offset, viewZoom);
        if (paintPending || scale.Covers(viewZoom, visible))
        {
            scale.Cancel();
            return;
        }

        scale.Schedule(() => sharpen(page, viewZoom));
    }

    public void Sharpen(
        int page,
        double viewZoom,
        int currentPage,
        double currentZoom,
        bool disposed,
        PdfPageRenderer renderer,
        PageImageScale scale,
        PageDetailRender detail,
        Size viewport,
        Point offset,
        Action show)
    {
        if (disposed || currentPage != page || currentZoom != viewZoom)
        {
            return;
        }

        if (scale.PageSize.Width <= 0 || scale.PageSize.Height <= 0 || viewport.Width <= 0 || viewport.Height <= 0)
        {
            return;
        }

        var clipRect = scale.ViewportClip(scale.PageSize, viewport, offset, viewZoom);
        if (clipRect.IsEmpty || scale.Covers(viewZoom, clipRect))
        {
            return;
        }

        var renderZoom = scale.TargetZoom(viewZoom);
        if (_cache.TryGet(page, renderZoom, out var cached)
            && cached.Bitmap is not null
            && cached.Zoom >= renderZoom
            && PageImageScale.Contains(cached.Clip, clipRect))
        {
            StoreCached(cached, page, viewZoom);
            show();
            return;
        }

        var clip = new PdfPageClip(clipRect.X, clipRect.Y, clipRect.Width, clipRect.Height);
        detail.Start(renderer, page, renderZoom, clip, image =>
        {
            StoreClip(image, clipRect, renderZoom, page, viewZoom);
            show();
        });
    }

    private void StoreCached(PageRaster raster, int page, double viewZoom)
    {
        _kind = Kind.Cached;
        _cached = raster;
        _page = page;
        _viewZoom = viewZoom;
    }

    private void StoreClip(PdfPageImage image, Rect clip, double zoom, int page, double viewZoom)
    {
        _kind = Kind.Clip;
        _image = image;
        _clip = clip;
        _zoom = zoom;
        _page = page;
        _viewZoom = viewZoom;
    }
}
