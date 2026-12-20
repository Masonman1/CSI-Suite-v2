using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class PageText
{
    internal static void Draw(DrawingContext context, Drawing content, IReadOnlyList<PageFragment> fragments)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(fragments);
        if (fragments.Count == 0)
        {
            return;
        }

        PageDrawing.Visit(content, (drawing, transform) =>
        {
            if (drawing is not GeometryDrawing && drawing is not GlyphRunDrawing)
            {
                return;
            }

            var bounds = PageDrawing.Map(drawing.Bounds, transform);
            if (!HitsAny(bounds, fragments))
            {
                return;
            }

            context.PushTransform(transform);
            context.DrawDrawing(drawing);
            context.Pop();
        });
    }

    private static bool HitsAny(Rect bounds, IReadOnlyList<PageFragment> fragments)
    {
        foreach (var fragment in fragments)
        {
            if (HighlightBand.HitsText(bounds, fragment))
            {
                return true;
            }
        }

        return false;
    }
}
