using System.Windows;

namespace PdfViewer;

internal sealed class CropMode
{
    private readonly CropSession _session = new();
    private bool _active;
    private bool _dragging;

    public bool IsActive => _active;

    public bool Begin()
    {
        var ended = Release();
        _active = true;
        _session.Clear();
        return ended;
    }

    public bool Stop()
    {
        var ended = Release();
        _active = false;
        _session.Clear();
        return ended;
    }

    public bool ClearRectangle()
    {
        var ended = Release();
        _session.Clear();
        return ended;
    }

    public void Press(Point pagePoint, Size pageSize, double handleSize)
    {
        _session.Press(pagePoint, pageSize, handleSize);
        _dragging = true;
    }

    public bool Move(Point pagePoint, Size pageSize)
    {
        if (!_dragging)
        {
            return false;
        }

        _session.Move(pagePoint, pageSize);
        return true;
    }

    public bool Release()
    {
        if (!_dragging)
        {
            return false;
        }

        _dragging = false;
        _session.Release();
        return true;
    }

    public bool TryPrepareConfirm(out Rect rectangle, out bool endedDrag)
    {
        rectangle = default;
        endedDrag = false;
        if (!_active)
        {
            return false;
        }

        endedDrag = Release();
        if (_session.Rectangle is not Rect rect || rect.Width <= 0 || rect.Height <= 0)
        {
            return false;
        }

        rectangle = rect;
        return true;
    }

    public void Finish()
    {
        _active = false;
        _session.Clear();
    }

    public bool Cancel()
    {
        if (!_active)
        {
            return false;
        }

        var ended = Release();
        _active = false;
        _session.Clear();
        return ended;
    }

    public void Apply(CropOverlay overlay, double zoom)
    {
        if (_session.Rectangle is Rect rect)
        {
            overlay.Show(rect, zoom);
        }
        else
        {
            overlay.Hide();
        }
    }
}
