using System.Windows;

namespace PdfViewer;

internal sealed class HandleDrag
{
    private readonly MarkupLayer _layer;
    private IMarkup? _item;
    private SurfaceCorner _corner;
    private bool _start;
    private bool _rotate;
    private int _vertex;

    public HandleDrag(MarkupLayer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        _layer = layer;
    }

    public bool Active => _item is not null;

    internal IMarkup? Item => _item;

    public bool Begin(IMarkup item, Point point)
    {
        ArgumentNullException.ThrowIfNull(item);
        _rotate = false;
        if (item is TextBoxMarkup text && SurfaceHandle.TryCorner(text.Bounds, point, out _corner))
        {
            _item = text;
            return true;
        }

        if (item is Surface.CalloutMarkup callout && SurfaceHandle.TryCorner(callout.Box, point, out _corner))
        {
            _item = callout;
            return true;
        }

        if (item is RectangleMarkup rectangle && SurfaceHandle.TryCorner(rectangle.Bounds, point, out _corner))
        {
            _item = rectangle;
            return true;
        }

        if (item is SegmentMarkup segment && segment.TryHandle(point, out _start))
        {
            _item = segment;
            return true;
        }

        if (item is CloudMarkup cloud && TryVertex(cloud, point, out _vertex))
        {
            _item = cloud;
            return true;
        }

        if (item is Surface.StampMarkup stamp && stamp.TryRotateHandle(point))
        {
            _item = stamp;
            _rotate = true;
            return true;
        }

        if (item is Surface.StampMarkup rotating && rotating.TryCorner(point, out _corner))
        {
            _item = rotating;
            _rotate = false;
            return true;
        }

        return false;
    }

    public void Move(Point point)
    {
        if (_item is null)
        {
            return;
        }

        Apply(point);
        _layer.Rebuild();
    }

    public void End()
    {
        if (_item is null)
        {
            return;
        }

        _item = null;
        _rotate = false;
        _layer.Rebuild();
    }

    public void Cancel()
    {
        _item = null;
        _rotate = false;
    }

    private void Apply(Point point)
    {
        if (_item is TextBoxMarkup text)
        {
            text.SetBox(SurfaceHandle.Drag(text.Bounds, _corner, point));
            return;
        }

        if (_item is Surface.CalloutMarkup callout)
        {
            callout.SetBox(SurfaceHandle.Drag(callout.Box, _corner, point));
            return;
        }

        if (_item is RectangleMarkup rectangle)
        {
            rectangle.SetBox(SurfaceHandle.Drag(rectangle.Bounds, _corner, point));
            return;
        }

        if (_item is SegmentMarkup segment)
        {
            segment.MoveHandle(_start, point);
            return;
        }

        if (_item is CloudMarkup cloud)
        {
            cloud.MoveHandle(_vertex, point);
            return;
        }

        if (_item is Surface.StampMarkup stamp)
        {
            if (_rotate)
            {
                stamp.RotateTo(point);
                return;
            }

            stamp.SetBox(SurfaceRotation.Resize(stamp.Bounds, stamp.Angle, _corner, point));
        }
    }

    private static bool TryVertex(CloudMarkup cloud, Point point, out int index)
    {
        for (var i = 0; i < cloud.Vertices.Count; i++)
        {
            if (SurfaceHandle.Contains(cloud.Vertices[i], point))
            {
                index = i;
                return true;
            }
        }

        index = -1;
        return false;
    }
}
