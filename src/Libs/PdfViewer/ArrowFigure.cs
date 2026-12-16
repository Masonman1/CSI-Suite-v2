using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal readonly record struct ArrowWing(Point Left, Point Right);

internal static class ArrowFigure
{
    private const double WingSpread = 0.5;

    internal static bool TryWing(Point tip, Point away, double size, out ArrowWing wing)
    {
        wing = default;
        var dx = tip.X - away.X;
        var dy = tip.Y - away.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length == 0 || size <= 0)
        {
            return false;
        }

        var ux = dx / length;
        var uy = dy / length;
        var spread = size * WingSpread;
        var baseX = tip.X - (ux * size);
        var baseY = tip.Y - (uy * size);
        wing = new ArrowWing(
            new Point(baseX + (-uy * spread), baseY + (ux * spread)),
            new Point(baseX - (-uy * spread), baseY - (ux * spread)));
        return true;
    }

    internal static void Draw(DrawingContext drawingContext, PdfMarkup markup, Pen pen, double zoom)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        ArgumentNullException.ThrowIfNull(markup);
        ArgumentNullException.ThrowIfNull(pen);
        if (markup.Kind != MarkupKind.Arrow)
        {
            return;
        }

        if (markup.Ends is ArrowEnds.End or ArrowEnds.Both)
        {
            DrawOne(drawingContext, markup.End, markup.Start, markup.Head, markup.HeadSize, pen, zoom);
        }

        if (markup.Ends is ArrowEnds.Start or ArrowEnds.Both)
        {
            DrawOne(drawingContext, markup.Start, markup.End, markup.Head, markup.HeadSize, pen, zoom);
        }
    }

    private static void DrawOne(DrawingContext drawingContext, Point tip, Point away, ArrowHead head, double size, Pen pen, double zoom)
    {
        if (!TryWing(tip, away, size, out var wing))
        {
            return;
        }

        var tipView = PageSpace.ToView(tip, zoom);
        var leftView = PageSpace.ToView(wing.Left, zoom);
        var rightView = PageSpace.ToView(wing.Right, zoom);
        if (head == ArrowHead.Open)
        {
            drawingContext.DrawLine(pen, tipView, leftView);
            drawingContext.DrawLine(pen, tipView, rightView);
            return;
        }

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(tipView, true, true);
            context.LineTo(leftView, true, false);
            context.LineTo(rightView, true, false);
        }

        geometry.Freeze();
        drawingContext.DrawGeometry(pen.Brush, null, geometry);
    }
}
