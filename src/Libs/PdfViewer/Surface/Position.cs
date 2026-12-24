using System.Windows;

namespace PdfViewer;

internal readonly record struct Position(
    DocumentViewMode Mode,
    double Zoom,
    int Page,
    Point Center,
    int AnchorPage,
    double OffsetWithinPage,
    double HorizontalOffset)
{
    public static Position SinglePage(int page, double zoom, Point center, double horizontalOffset)
    {
        return new Position(DocumentViewMode.SinglePage, zoom, page, center, 0, 0, horizontalOffset);
    }

    public static Position Continuous(int anchorPage, double zoom, double offsetWithinPage, double horizontalOffset)
    {
        return new Position(DocumentViewMode.Continuous, zoom, anchorPage, default, anchorPage, offsetWithinPage, horizontalOffset);
    }
}
