using System.Windows;
using System.Windows.Controls;

namespace PdfViewer;

internal sealed class SinglePagePresentation
{
    private readonly Grid _root;

    public SinglePagePresentation(SurfacePageView page, Grid root)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(root);
        Page = page;
        _root = root;
    }

    public SurfacePageView Page { get; }

    public event EventHandler<SinglePageStateEventArgs>? Reading;

    public event EventHandler? Leaving;

    public event EventHandler<DocumentSession>? Binding;

    public event EventHandler<Position>? Positioning;

    public event EventHandler<int>? Holding;

    public event EventHandler? PageChanged;

    public event EventHandler<SinglePageRenderEventArgs>? Rendering;

    public event EventHandler<SinglePageRenderEventArgs>? Rendered;

    public event Action<int, PageSurface>? Attaching;

    public event Action<DocumentSession, Position?>? ViewApplying;

    public event EventHandler? Recorded;

    public void Reveal()
    {
        Page.Visibility = Visibility.Visible;
    }

    public void Hide()
    {
        Page.Visibility = Visibility.Collapsed;
    }

    public void Show(PageSurface surface)
    {
        Page.Show(surface);
    }

    public void Place(Position position, double pageWidth)
    {
        if (position.Zoom > 0 && double.IsFinite(position.Zoom))
        {
            Page.PlaceCenter(
                position.Zoom,
                new Point(
                    PlaceCenterX(position, pageWidth),
                    position.Center.Y));
        }
    }

    public Position? ShowFitted(int page, Size pageSize)
    {
        var view = Page.RenderSize;
        if (view.Width <= 0 || view.Height <= 0)
        {
            view = _root.RenderSize;
        }

        var zoom = FitZoom(view, pageSize, FitStyle.Both);
        if (zoom <= 0)
        {
            return null;
        }

        return FromCenter(page, zoom, new Point(pageSize.Width / 2, pageSize.Height / 2), pageSize.Width);
    }

    public Position? FitWidth(int page, Size pageSize)
    {
        var view = Page.RenderSize;
        var zoom = FitZoom(view, pageSize, FitStyle.Width);
        if (zoom <= 0)
        {
            return null;
        }

        return FromCenter(page, zoom, new Point(view.Width / (2 * zoom), view.Height / (2 * zoom)), pageSize.Width);
    }

    public async Task Present(DocumentSession session, int page, bool record, Position? historical = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!Page.Dispatcher.CheckAccess())
        {
            await Page.Dispatcher.InvokeAsync(() => Present(session, page, record, historical)).Task.Unwrap().ConfigureAwait(true);
            return;
        }

        var state = Read(page);
        var switching = !ReferenceEquals(state.Session, session) || state.CurrentPage != page || !state.Held;
        if (switching && state.Session is not null)
        {
            Leaving?.Invoke(this, EventArgs.Empty);
        }

        Binding?.Invoke(this, session);
        state = Read(page);
        Positioning?.Invoke(this, historical ?? FromCenter(page, state.Zoom, state.Center, state.PageWidth));
        if (switching)
        {
            Holding?.Invoke(this, page);
        }

        var surface = session.Page(page);
        Show(surface);
        PageChanged?.Invoke(this, EventArgs.Empty);
        var render = new SinglePageRenderEventArgs();
        Rendering?.Invoke(this, render);
        try
        {
            await session.EnsureRenderedAsync(page, render.Token).ConfigureAwait(true);
            state = Read(page);
            if (render.Token.IsCancellationRequested || state.CurrentPage != page)
            {
                return;
            }

            IReadOnlyList<PageFragment>? fragments = null;
            if (state.Text || HasHighlight(surface))
            {
                fragments = await session.FragmentsAsync(page);
            }

            await Page.Dispatcher.InvokeAsync(() =>
            {
                state = Read(page);
                if (render.Token.IsCancellationRequested || state.CurrentPage != page)
                {
                    return;
                }

                if (fragments is not null)
                {
                    Page.SetFragments(fragments);
                }

                Attaching?.Invoke(page, surface);
                ViewApplying?.Invoke(session, historical);
                if (record)
                {
                    Recorded?.Invoke(this, EventArgs.Empty);
                }
            }).Task.ConfigureAwait(true);
        }
        finally
        {
            Rendered?.Invoke(this, render);
        }
    }

    public Position FromCenter(int page, double zoom, Point center, double pageWidth)
    {
        var horizontal = LocalHorizontal(center.X, pageWidth, zoom, ViewportWidth());
        return Position.SinglePage(
            page,
            zoom,
            new Point(horizontal, center.Y),
            horizontal);
    }

    public double LocalHorizontal(double centerX, double pageWidth, double zoom, double viewportWidth)
    {
        if (pageWidth <= 0 || viewportWidth <= 0)
        {
            return centerX;
        }

        return ViewportPages.CenterX(centerX, pageWidth, viewportWidth, zoom);
    }

    public double ViewportWidth()
    {
        if (Page.RenderSize.Width > 0)
        {
            return Page.RenderSize.Width;
        }

        return _root.RenderSize.Width;
    }

    internal static double FitZoom(Size view, Size page, FitStyle style)
    {
        if (style == FitStyle.Width)
        {
            if (page.Width <= 0 || view.Width <= 0 || !double.IsFinite(page.Width) || !double.IsFinite(view.Width))
            {
                return 0;
            }

            return SurfacePageView.ClampZoom(view.Width / page.Width);
        }

        if (page.Width <= 0 || page.Height <= 0 || view.Width <= 0 || view.Height <= 0
            || !double.IsFinite(page.Width) || !double.IsFinite(page.Height)
            || !double.IsFinite(view.Width) || !double.IsFinite(view.Height))
        {
            return 0;
        }

        return SurfacePageView.ClampZoom(Math.Min(view.Width / page.Width, view.Height / page.Height));
    }

    private SinglePageStateEventArgs Read(int page)
    {
        var state = new SinglePageStateEventArgs(page);
        Reading?.Invoke(this, state);
        return state;
    }

    private double PlaceCenterX(Position position, double pageWidth)
    {
        var viewportWidth = ViewportWidth();
        if (pageWidth <= 0 || viewportWidth <= 0)
        {
            return position.Center.X;
        }

        return ViewportPages.CenterX(position.HorizontalOffset, pageWidth, viewportWidth, position.Zoom);
    }

    private static bool HasHighlight(PageSurface surface)
    {
        foreach (var item in surface.Layer.Items)
        {
            if (item is HighlightMarkup)
            {
                return true;
            }
        }

        return false;
    }

    internal enum FitStyle
    {
        Width,
        Both
    }
}
