using System.Windows.Controls;

namespace PdfViewer;

internal sealed class PendingOffset
{
    private bool _applyHorizontal;
    private bool _fromBottom;
    private double _horizontal;
    private double _vertical;

    public bool HasValue { get; private set; }

    public void Queue(double horizontal, double vertical, bool applyHorizontal, bool fromBottom)
    {
        HasValue = true;
        _applyHorizontal = applyHorizontal;
        _fromBottom = fromBottom;
        if (applyHorizontal)
        {
            _horizontal = horizontal;
        }

        _vertical = vertical;
    }

    public void Clear()
    {
        HasValue = false;
    }

    public void Apply(ScrollViewer viewport)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        if (!HasValue || viewport.ViewportHeight <= 0)
        {
            return;
        }

        viewport.UpdateLayout();
        if (_applyHorizontal)
        {
            viewport.ScrollToHorizontalOffset(_horizontal);
        }

        var vertical = _fromBottom
            ? Math.Max(0, viewport.ScrollableHeight - _vertical)
            : _vertical;
        HasValue = false;
        viewport.ScrollToVerticalOffset(vertical);
    }
}
