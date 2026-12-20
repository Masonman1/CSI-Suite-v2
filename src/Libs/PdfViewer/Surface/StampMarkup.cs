using System.Windows;
using System.Windows.Media;

namespace PdfViewer.Surface;

internal sealed class StampMarkup : IMarkup
{
    private readonly byte[] _pdf;
    private readonly DrawingImage _image;
    private Rect _bounds;
    private double _angle;

    public StampMarkup(byte[] pdf, DrawingImage image, Rect bounds, double angle = 0)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(image);
        if (pdf.Length == 0)
        {
            throw new ArgumentException("Stamp PDF is required.", nameof(pdf));
        }

        if (bounds.IsEmpty || !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height) || bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new ArgumentException("Stamp bounds are required.", nameof(bounds));
        }

        if (!double.IsFinite(angle))
        {
            throw new ArgumentException("Stamp rotation is required.", nameof(angle));
        }

        _pdf = pdf.ToArray();
        _image = image;
        _bounds = bounds;
        _angle = angle;
    }

    public Rect Bounds => _bounds;

    public double Angle => _angle;

    internal byte[] Pdf => _pdf.ToArray();

    public bool HitTest(Point point)
    {
        return HitsHandle(point) || Contains(point);
    }

    public bool HitsHandle(Point point)
    {
        return TryRotateHandle(point) || TryCorner(point, out _);
    }

    public bool TryCorner(Point point, out SurfaceCorner corner)
    {
        return SurfaceHandle.TryCorner(_bounds, Local(point), out corner);
    }

    public bool TryRotateHandle(Point point)
    {
        return SurfaceHandle.Contains(SurfaceHandle.RotateCenter(_bounds), Local(point));
    }

    public void SetBox(Rect box)
    {
        _bounds = box;
    }

    public void RotateTo(Point point)
    {
        _angle = SurfaceRotation.AngleTo(SurfaceRotation.Center(_bounds), point);
    }

    public void Translate(Vector offset)
    {
        _bounds = Rect.Offset(_bounds, offset);
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Push(context);
        context.DrawImage(_image, _bounds);
        Pop(context);
    }

    public DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        var pen = new Pen(
            OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey),
            OverlayResources.Get<double>(OverlayResources.PenWidthKey));
        pen.Freeze();
        Push(context);
        context.DrawRectangle(null, pen, _bounds);
        SurfaceHandle.DrawCorners(context, pen, _bounds);
        SurfaceHandle.Draw(context, pen, SurfaceHandle.RotateCenter(_bounds));
        Pop(context);
        return group;
    }

    internal static StampMarkup Restore(Rect bounds, byte[] pdf, double angle = 0)
    {
        var appearance = StampAppearance.Read(pdf);
        return new StampMarkup(pdf, appearance.Image, bounds, angle);
    }

    private bool Contains(Point point)
    {
        return _bounds.Width > 0 && _bounds.Height > 0 && _bounds.Contains(Local(point));
    }

    private Point Local(Point point)
    {
        return SurfaceRotation.Unrotate(point, SurfaceRotation.Center(_bounds), _angle);
    }

    private void Push(DrawingContext context)
    {
        if (_angle == 0)
        {
            return;
        }

        var center = SurfaceRotation.Center(_bounds);
        context.PushTransform(new RotateTransform(_angle, center.X, center.Y));
    }

    private void Pop(DrawingContext context)
    {
        if (_angle == 0)
        {
            return;
        }

        context.Pop();
    }
}
