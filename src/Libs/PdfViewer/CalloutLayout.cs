using System.Windows;

namespace PdfViewer;

internal static class CalloutLayout
{
    internal static Point Attachment(Rect box, Point tip)
    {
        var centerX = box.Left + (box.Width / 2);
        var centerY = box.Top + (box.Height / 2);
        var dx = tip.X - centerX;
        var dy = tip.Y - centerY;
        if (dx == 0 && dy == 0)
        {
            return new Point(centerX, centerY);
        }

        var scale = double.PositiveInfinity;
        if (dx != 0)
        {
            var edge = dx > 0 ? box.Right : box.Left;
            var tx = (edge - centerX) / dx;
            if (tx > 0)
            {
                scale = Math.Min(scale, tx);
            }
        }

        if (dy != 0)
        {
            var edge = dy > 0 ? box.Bottom : box.Top;
            var ty = (edge - centerY) / dy;
            if (ty > 0)
            {
                scale = Math.Min(scale, ty);
            }
        }

        return new Point(centerX + (dx * scale), centerY + (dy * scale));
    }

    internal static bool HasLength(Rect box, Point tip)
    {
        var anchor = Attachment(box, tip);
        var dx = tip.X - anchor.X;
        var dy = tip.Y - anchor.Y;
        return Math.Sqrt((dx * dx) + (dy * dy)) >= MarkupSession.MinimumSize;
    }

    internal static PdfMarkup Box(CalloutMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        return new PdfMarkup(
            MarkupKind.Rectangle,
            markup.Page,
            markup.Start,
            markup.End,
            markup.Color,
            markup.Thickness,
            markup.Opacity);
    }

    internal static PdfMarkup Arrow(CalloutMarkup markup, Point tip)
    {
        ArgumentNullException.ThrowIfNull(markup);
        return new PdfMarkup(
            MarkupKind.Arrow,
            markup.Page,
            Attachment(new Rect(markup.Start, markup.End), tip),
            tip,
            markup.Color,
            markup.Thickness,
            markup.Opacity,
            markup.Ends,
            markup.Head,
            markup.HeadSize);
    }

    internal static bool Hits(CalloutMarkup markup, Point pagePoint)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (MarkupSession.Hits(Box(markup), pagePoint))
        {
            return true;
        }

        foreach (var tip in markup.Leaders)
        {
            if (MarkupSession.Hits(Arrow(markup, tip), pagePoint))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool Hits(CalloutMarkup markup, Rect pageRect)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (MarkupSession.Hits(Box(markup), pageRect))
        {
            return true;
        }

        foreach (var tip in markup.Leaders)
        {
            if (MarkupSession.Hits(Arrow(markup, tip), pageRect))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool HitsBox(CalloutMarkup markup, Point pagePoint)
    {
        ArgumentNullException.ThrowIfNull(markup);
        return MarkupSession.Hits(Box(markup), pagePoint);
    }

    internal static bool TryHitHandle(CalloutMarkup markup, Point pagePoint, double handleSize, out CalloutGrip grip)
    {
        ArgumentNullException.ThrowIfNull(markup);
        for (var index = markup.Leaders.Count - 1; index >= 0; index--)
        {
            var tip = markup.Leaders[index];
            var stub = new PdfMarkup(
                MarkupKind.Line,
                markup.Page,
                tip,
                tip,
                markup.Color,
                markup.Thickness,
                markup.Opacity);
            if (MarkupSession.TryHitHandle(stub, pagePoint, handleSize, out _))
            {
                grip = CalloutGrip.Tip(index);
                return true;
            }
        }

        if (MarkupSession.TryHitHandle(Box(markup), pagePoint, handleSize, out var handle))
        {
            grip = CalloutGrip.Box(handle);
            return true;
        }

        grip = default;
        return false;
    }

    internal static void VisitHandles(CalloutMarkup markup, Action<CalloutGrip, Point> visit)
    {
        ArgumentNullException.ThrowIfNull(markup);
        ArgumentNullException.ThrowIfNull(visit);
        MarkupSession.VisitHandles(Box(markup), (handle, point) => visit(CalloutGrip.Box(handle), point));
        for (var index = 0; index < markup.Leaders.Count; index++)
        {
            visit(CalloutGrip.Tip(index), markup.Leaders[index]);
        }
    }
}
