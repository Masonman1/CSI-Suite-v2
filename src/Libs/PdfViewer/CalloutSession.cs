using System.Windows;

namespace PdfViewer;

internal sealed class CalloutSession
{
    private bool _live;
    private Point _current;
    private Size _page;

    public bool IsLive => _live;

    public Point Current => _current;

    public Size PageSize => _page;

    public void Begin(Point pagePoint, Size pageSize)
    {
        _live = true;
        _page = pageSize;
        _current = PagePoint.Clamp(pagePoint, pageSize);
    }

    public void Move(Point pagePoint, Size pageSize)
    {
        if (!_live)
        {
            return;
        }

        _page = pageSize;
        _current = PagePoint.Clamp(pagePoint, pageSize);
    }

    public void Cancel()
    {
        _live = false;
    }
}
