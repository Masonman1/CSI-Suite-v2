using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal sealed class StampMarkupSession
{
    private const double MinimumSize = 1;

    private bool _dragging;
    private Size _pageSize;
    private Point _anchor;
    private Point _current;

    public void Press(Point pagePoint, Size pageSize)
    {
        _dragging = true;
        _pageSize = pageSize;
        _anchor = PagePoint.Clamp(pagePoint, pageSize);
        _current = _anchor;
    }

    public void Move(Point pagePoint, Size pageSize)
    {
        if (!_dragging)
        {
            return;
        }

        _current = PagePoint.Clamp(pagePoint, pageSize);
    }

    public StampMarkup? Draft(StampKind kind, int page)
    {
        if (!_dragging)
        {
            return null;
        }

        return Create(kind, page);
    }

    public StampMarkup? Draft(BitmapSource image, int page)
    {
        if (!_dragging)
        {
            return null;
        }

        return Create(image, page);
    }

    public StampMarkup? Release(StampKind kind, int page)
    {
        if (!_dragging)
        {
            return null;
        }

        _dragging = false;
        return Create(kind, page);
    }

    public StampMarkup? Release(BitmapSource image, int page)
    {
        if (!_dragging)
        {
            return null;
        }

        _dragging = false;
        return Create(image, page);
    }

    public StampMarkup? Draft(byte[] pdf, DrawingImage drawing, Size pageSize, int page)
    {
        if (!_dragging)
        {
            return null;
        }

        return Create(pdf, drawing, pageSize, page);
    }

    public StampMarkup? Release(byte[] pdf, DrawingImage drawing, Size pageSize, int page)
    {
        if (!_dragging)
        {
            return null;
        }

        _dragging = false;
        return Create(pdf, drawing, pageSize, page);
    }

    public void Cancel()
    {
        _dragging = false;
    }

    private StampMarkup Create(StampKind kind, int page)
    {
        return new StampMarkup(kind, page, _anchor, Scale());
    }

    private StampMarkup Create(BitmapSource image, int page)
    {
        return new StampMarkup(image, page, _anchor, Scale());
    }

    private StampMarkup Create(byte[] pdf, DrawingImage drawing, Size pageSize, int page)
    {
        var scale = Scale();
        var position = scale == StampMarkup.DefaultScale
            ? StampMarkupLayout.Centered(_anchor, pageSize, _pageSize)
            : _anchor;
        return new StampMarkup(pdf, drawing, pageSize, page, position, scale);
    }

    private double Scale()
    {
        var width = _current.X - _anchor.X;
        var height = _current.Y - _anchor.Y;
        var distance = Math.Sqrt((width * width) + (height * height));
        return distance < MinimumSize ? StampMarkup.DefaultScale : distance;
    }
}
