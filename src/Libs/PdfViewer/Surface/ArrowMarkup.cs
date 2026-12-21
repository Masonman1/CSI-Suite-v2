using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class ArrowMarkup : SegmentMarkup
{
    public ArrowMarkup(Point start, Point end, SurfaceStroke stroke)
        : base(start, end, stroke)
    {
    }

    public override void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        SurfaceArrow.Draw(context, StrokePen(), Start, End, ArrowSize);
    }
}
