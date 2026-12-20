using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class LineMarkup : SegmentMarkup
{
    public LineMarkup(Point start, Point end, SurfaceStroke stroke)
        : base(start, end, stroke)
    {
    }

    public override void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawLine(StrokePen(), Start, End);
    }
}
