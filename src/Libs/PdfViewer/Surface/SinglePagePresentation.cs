using System.Windows;
using System.Windows.Controls;

namespace PdfViewer;

internal sealed class SinglePagePresentation
{
    private readonly Grid _root;
    private readonly Func<DocumentViewState> _view;
    private readonly Func<DocumentSession?> _session;
    private readonly Func<int, bool> _held;
    private readonly Action<DocumentSession?> _bind;
    private readonly Action<Position> _setPosition;
    private readonly Func<Position> _read;
    private readonly Action<PageViewState> _write;
    private readonly Action<Position> _pushHistory;
    private readonly Action<bool> _setRecord;
    private readonly Func<bool> _record;
    private readonly Func<bool> _textTool;
    private readonly Action<int, PageSurface> _attach;
    private readonly Action<DocumentSession, Position?> _applyView;
    private readonly Func<int, double> _pageWidth;
    private readonly Func<(CancellationToken Token, TaskCompletionSource Signal)> _beginRender;
    private readonly Action<TaskCompletionSource> _endRender;

    public SinglePagePresentation(
        SurfacePageView page,
        Grid root,
        Func<DocumentViewState> view,
        Func<DocumentSession?> session,
        Func<int, bool> held,
        Action<DocumentSession?> bind,
        Action<Position> setPosition,
        Func<Position> read,
        Action<PageViewState> write,
        Action<Position> pushHistory,
        Action<bool> setRecord,
        Func<bool> record,
        Func<bool> textTool,
        Action<int, PageSurface> attach,
        Action<DocumentSession, Position?> applyView,
        Func<int, double> pageWidth,
        Func<(CancellationToken Token, TaskCompletionSource Signal)> beginRender,
        Action<TaskCompletionSource> endRender)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(bind);
        ArgumentNullException.ThrowIfNull(setPosition);
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(write);
        ArgumentNullException.ThrowIfNull(pushHistory);
        ArgumentNullException.ThrowIfNull(setRecord);
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(textTool);
        ArgumentNullException.ThrowIfNull(attach);
        ArgumentNullException.ThrowIfNull(applyView);
        ArgumentNullException.ThrowIfNull(pageWidth);
        ArgumentNullException.ThrowIfNull(beginRender);
        ArgumentNullException.ThrowIfNull(endRender);
        Page = page;
        _root = root;
        _view = view;
        _session = session;
        _held = held;
        _bind = bind;
        _setPosition = setPosition;
        _read = read;
        _write = write;
        _pushHistory = pushHistory;
        _setRecord = setRecord;
        _record = record;
        _textTool = textTool;
        _attach = attach;
        _applyView = applyView;
        _pageWidth = pageWidth;
        _beginRender = beginRender;
        _endRender = endRender;
    }

    public SurfacePageView Page { get; }

    public event EventHandler? Leaving;

    public event EventHandler<int>? Holding;

    public event EventHandler? PageChanged;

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
        if (_view().Page < 1)
        {
            return;
        }

        _bind(session);
        var view = Page.RenderSize;
        if (view.Width <= 0 || view.Height <= 0)
        {
            view = _root.RenderSize;
        }

        var size = session.PageSize(_view().Page);
        var zoom = FitZoom(view, size, FitStyle.Both);
        if (zoom <= 0)
        {
            return;
        }

        var position = FromCenter(_view().Page, zoom, new Point(size.Width / 2, size.Height / 2));
        _setPosition(position);
        _write(new PageViewState(_view().Position.Page, _view().Position.Zoom, _view().Position.Center));
        _pushHistory(_read());
    }

    public void FitWidth(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var size = session.PageSize(_view().Page);
        var view = Page.RenderSize;
        var zoom = FitZoom(view, size, FitStyle.Width);
        if (zoom <= 0)
        {
            return;
        }

        _setPosition(FromCenter(_view().Page, zoom, new Point(view.Width / (2 * zoom), view.Height / (2 * zoom))));
        _write(new PageViewState(_view().Page, zoom, Page.Center()));
        _pushHistory(_read());
    }

    public async Task Present(DocumentSession session, int page, bool record, Position? historical = null)
    {
        if (!Page.Dispatcher.CheckAccess())
        {
            await Page.Dispatcher.InvokeAsync(() => Present(session, page, record, historical)).Task.Unwrap().ConfigureAwait(true);
            return;
        }

        var outgoingSession = _session();
        var outgoingPage = _view().Page;
        var switching = !ReferenceEquals(outgoingSession, session) || outgoingPage != page || !_held(page);
        if (switching && outgoingSession is not null)
        {
            Leaving?.Invoke(this, EventArgs.Empty);
        }

        _bind(session);
        _setPosition(historical ?? FromCenter(page, _view().Zoom, _view().Center));
        if (switching)
        {
            Holding?.Invoke(this, page);
        }

        var surface = session.Page(page);
        Show(surface);
        _setRecord(record);
        PageChanged?.Invoke(this, EventArgs.Empty);
        var render = _beginRender();
        try
        {
            await FinishShowAsync(session, page, surface, render.Token, historical).ConfigureAwait(true);
        }
        finally
        {
            _endRender(render.Signal);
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
        var pageWidth = _pageWidth(page);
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
        if (cancellationToken.IsCancellationRequested || _view().Page != page)
        {
            return;
        }

        IReadOnlyList<PageFragment>? fragments = null;
        if (_textTool() || HasHighlight(surface))
        {
            fragments = await session.FragmentsAsync(page);
        }

        await Page.Dispatcher.InvokeAsync(() =>
        {
            if (cancellationToken.IsCancellationRequested || _view().Page != page)
            {
                return;
            }

            if (fragments is not null)
            {
                Page.SetFragments(fragments);
            }

            _attach(page, surface);
            _applyView(session, historical);
            if (_record())
            {
                _pushHistory(_read());
            }

        }).Task.ConfigureAwait(true);
    }

    private double PlaceCenterX(Position position)
    {
        var pageWidth = _pageWidth(position.Page);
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
