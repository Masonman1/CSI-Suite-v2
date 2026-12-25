using System.Windows;
using System.Windows.Controls;

namespace PdfViewer;

internal sealed class SinglePagePresentation
{
    private readonly DocumentPane _pane;
    private readonly Grid _root;

    public SinglePagePresentation(DocumentPane pane, SurfacePageView page, Grid root)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(root);
        _pane = pane;
        Page = page;
        _root = root;
    }

    public SurfacePageView Page { get; }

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

    public void Place(Position position)
    {
        if (position.Zoom > 0 && double.IsFinite(position.Zoom))
        {
            Page.PlaceCenter(
                position.Zoom,
                new Point(
                    PlaceCenterX(position),
                    position.Center.Y));
        }
    }

    public void ShowFitted(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_pane.View.Page < 1)
        {
            return;
        }

        _pane.Bind(session);
        var view = Page.RenderSize;
        if (view.Width <= 0 || view.Height <= 0)
        {
            view = _root.RenderSize;
        }

        var size = session.PageSize(_pane.View.Page);
        var zoom = FitZoom(view, size, FitStyle.Both);
        if (zoom <= 0)
        {
            return;
        }

        var position = FromCenter(_pane.View.Page, zoom, new Point(size.Width / 2, size.Height / 2));
        _pane.SetPosition(position);
        _pane.View.Write(new PageViewState(_pane.View.Position.Page, _pane.View.Position.Zoom, _pane.View.Position.Center));
        _pane.History.Push(_pane.Read());
    }

    public void FitWidth(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var size = session.PageSize(_pane.View.Page);
        var view = Page.RenderSize;
        var zoom = FitZoom(view, size, FitStyle.Width);
        if (zoom <= 0)
        {
            return;
        }

        _pane.SetPosition(FromCenter(_pane.View.Page, zoom, new Point(view.Width / (2 * zoom), view.Height / (2 * zoom))));
        _pane.View.Write(new PageViewState(_pane.View.Page, zoom, Page.Center()));
        _pane.History.Push(_pane.Read());
    }

    public async Task Present(DocumentSession session, int page, bool record, Position? historical = null)
    {
        if (!Page.Dispatcher.CheckAccess())
        {
            await Page.Dispatcher.InvokeAsync(() => Present(session, page, record, historical)).Task.Unwrap().ConfigureAwait(true);
            return;
        }

        var outgoingSession = _pane.Session;
        var outgoingPage = _pane.View.Page;
        var switching = !ReferenceEquals(outgoingSession, session) || outgoingPage != page || !_pane.Held.Contains(page);
        if (switching && outgoingSession is not null)
        {
            _pane.DropHeld();
        }

        _pane.Bind(session);
        _pane.SetPosition(historical ?? FromCenter(page, _pane.View.Zoom, _pane.View.Center));
        if (switching)
        {
            session.Hold(page);
            _pane.Held.Add(page);
        }

        var surface = session.Page(page);
        Show(surface);
        _pane.Record = record;
        _pane.RaisePageChanged();
        _pane.CancelRender();
        var cancel = new CancellationTokenSource();
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _pane.Render = cancel;
        _pane.RenderWork = done.Task;
        try
        {
            await FinishShowAsync(session, page, surface, cancel.Token, historical).ConfigureAwait(true);
        }
        finally
        {
            done.TrySetResult();
        }
    }

    public Position FromCenter(int page, double zoom, Point center)
    {
        var horizontal = LocalHorizontal(center.X, page, zoom, ViewportWidth());
        return Position.SinglePage(
            page,
            zoom,
            new Point(horizontal, center.Y),
            horizontal);
    }

    public double LocalHorizontal(double centerX, int page, double zoom, double viewportWidth)
    {
        var pageWidth = _pane.PageWidth(page);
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

    private async Task FinishShowAsync(DocumentSession session, int page, PageSurface surface, CancellationToken cancellationToken, Position? historical)
    {
        await session.EnsureRenderedAsync(page, cancellationToken);
        if (cancellationToken.IsCancellationRequested || _pane.View.Page != page)
        {
            return;
        }

        IReadOnlyList<PageFragment>? fragments = null;
        if (_pane.TextTool || HasHighlight(surface))
        {
            fragments = await session.FragmentsAsync(page);
        }

        await Page.Dispatcher.InvokeAsync(() =>
        {
            if (cancellationToken.IsCancellationRequested || _pane.View.Page != page)
            {
                return;
            }

            if (fragments is not null)
            {
                Page.SetFragments(fragments);
            }

            _pane.Attach?.Invoke(page, surface);
            _pane.ApplyView(session, historical);
            if (_pane.Record)
            {
                _pane.History.Push(_pane.Read());
            }

        }).Task.ConfigureAwait(true);
    }

    private double PlaceCenterX(Position position)
    {
        var pageWidth = _pane.PageWidth(position.Page);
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
