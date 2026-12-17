using System.Windows;

namespace PdfViewer;

internal static class CalloutLayout
{
    internal static Size BoxSize
    {
        get
        {
            return new Size(
                OverlayResources.Get<double>(OverlayResources.CalloutWidthKey),
                OverlayResources.Get<double>(OverlayResources.CalloutHeightKey));
        }
    }

    internal static Rect BoxAt(Point cursor, Size pageSize)
    {
        var preferred = BoxSize;
        var width = preferred.Width;
        var height = preferred.Height;
        if (pageSize.Width > 0 && width > pageSize.Width)
        {
            width = pageSize.Width;
        }

        if (pageSize.Height > 0 && height > pageSize.Height)
        {
            height = pageSize.Height;
        }

        var x = cursor.X;
        var y = cursor.Y;
        if (pageSize.Width >= width && width > 0)
        {
            x = Math.Min(Math.Max(0, x), pageSize.Width - width);
        }

        if (pageSize.Height >= height && height > 0)
        {
            y = Math.Min(Math.Max(0, y), pageSize.Height - height);
        }

        return new Rect(x, y, width, height);
    }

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
        if (MarkupSession.TryHitHandle(Box(markup), pagePoint, handleSize, out var handle))
        {
            grip = CalloutGrip.Box(handle);
            return true;
        }

        grip = default;
        return false;
    }

    internal static bool TryHitDelete(CalloutMarkup markup, Point pagePoint, double handleSize, out int leader)
    {
        ArgumentNullException.ThrowIfNull(markup);
        for (var index = markup.Leaders.Count - 1; index >= 0; index--)
        {
            if (HitsHandle(markup, DeletePoint(markup, index), pagePoint, handleSize))
            {
                leader = index;
                return true;
            }
        }

        leader = -1;
        return false;
    }

    internal static Point DeletePoint(CalloutMarkup markup, int index)
    {
        ArgumentNullException.ThrowIfNull(markup);
        var tip = markup.Leaders[index];
        var anchor = Attachment(new Rect(markup.Start, markup.End), tip);
        var dx = anchor.X - tip.X;
        var dy = anchor.Y - tip.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        var inset = markup.HeadSize + (OverlayResources.Get<double>(OverlayResources.HandleSizeKey) / 2);
        if (length <= MarkupSession.MinimumSize)
        {
            return tip;
        }

        var distance = Math.Min(inset, length / 2);
        var scale = distance / length;
        return new Point(tip.X + (dx * scale), tip.Y + (dy * scale));
    }

    internal static void VisitHandles(CalloutMarkup markup, Action<CalloutGrip, Point> visit)
    {
        ArgumentNullException.ThrowIfNull(markup);
        ArgumentNullException.ThrowIfNull(visit);
        MarkupSession.VisitHandles(Box(markup), (handle, point) => visit(CalloutGrip.Box(handle), point));
        for (var index = 0; index < markup.Leaders.Count; index++)
        {
            visit(CalloutGrip.Delete(index), DeletePoint(markup, index));
        }
    }

    private static bool HitsHandle(CalloutMarkup markup, Point handle, Point pagePoint, double handleSize)
    {
        var stub = new PdfMarkup(
            MarkupKind.Line,
            markup.Page,
            handle,
            handle,
            markup.Color,
            markup.Thickness,
            markup.Opacity);
        return MarkupSession.TryHitHandle(stub, pagePoint, handleSize, out _);
    }
}
