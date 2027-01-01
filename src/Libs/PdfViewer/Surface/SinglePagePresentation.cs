using System.Windows;
using System.Windows.Controls;
using System.Diagnostics.CodeAnalysis;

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

    public Position FromCenter(int page, double zoom, Point center, double pageWidth)
    {
        var horizontal = LocalHorizontal(center.X, pageWidth, zoom, ViewportWidth());
        return Position.SinglePage(
            page,
            zoom,
            new Point(horizontal, center.Y),
            horizontal);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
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

    private double PlaceCenterX(Position position, double pageWidth)
    {
        var viewportWidth = ViewportWidth();
        if (pageWidth <= 0 || viewportWidth <= 0)
        {
            return position.Center.X;
        }

        return ViewportPages.CenterX(position.HorizontalOffset, pageWidth, viewportWidth, position.Zoom);
    }

    internal enum FitStyle
    {
        Width,
        Both
    }
}
