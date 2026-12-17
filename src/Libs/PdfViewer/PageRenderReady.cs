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
    }

    private Kind _kind;
    private PdfPageImage _image;
    private Size _pageSize;
    private Rect _clip;
    private double _zoom;
    private int _page;
    private double _viewZoom;

    public int BasedPage { get; private set; }

    public void Reset()
    {
        BasedPage = 0;
        _kind = Kind.None;
    }

    public void ClearBase()
    {
        BasedPage = 0;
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
        _kind = Kind.None;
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

        var visible = scale.ViewportClip(scale.PageSize, viewport, offset, viewZoom);
        if (readyViewZoom != viewZoom || scale.RenderedZoom <= 0 || visible.IsEmpty || !clip.IntersectsWith(visible))
        {
            Arm(currentPage, viewZoom, paintPending, scale, detail, viewport, offset, sharpen);
            return true;
        }

        scale.Composite(target, image, clip, zoom);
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

        var target = scale.TargetZoom(viewZoom);

        var clip = new PdfPageClip(clipRect.X, clipRect.Y, clipRect.Width, clipRect.Height);
        detail.Start(renderer, page, target, clip, image =>
        {
            StoreClip(image, clipRect, target, page, viewZoom);
            show();
        });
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
