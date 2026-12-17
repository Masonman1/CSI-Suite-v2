using System.Windows;
using System.Windows.Media;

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

    internal static double Pad => OverlayResources.Get<double>(OverlayResources.CalloutPadKey);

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

    internal static Rect TextBounds(Rect box)
    {
        var pad = Pad;
        return new Rect(box.X + pad, box.Y + pad, Math.Max(0, box.Width - (pad * 2)), Math.Max(0, box.Height - (pad * 2)));
    }

    internal static Rect Fit(CalloutMarkup markup, double pixelsPerDip, Size pageSize)
    {
        ArgumentNullException.ThrowIfNull(markup);
        var pad = Pad;
        var dip = pixelsPerDip > 0 ? pixelsPerDip : 1;
        var availableWidth = pageSize.Width > markup.Start.X ? pageSize.Width - markup.Start.X : pad * 2;
        var availableHeight = pageSize.Height > markup.Start.Y ? pageSize.Height - markup.Start.Y : pad * 2;
        var innerLimit = Math.Max(0, availableWidth - (pad * 2));
        var natural = Measure(markup, dip, null);
        double? maxWidth = natural.Width + (pad * 2) > availableWidth && innerLimit > 0 ? innerLimit : null;
        var measured = maxWidth is null ? natural : Measure(markup, dip, maxWidth);
        var width = Math.Max(MarkupSession.MinimumSize, measured.Width + (pad * 2));
        var height = Math.Max(MarkupSession.MinimumSize, measured.Height + (pad * 2));
        if (pageSize.Width > 0)
        {
            width = Math.Min(width, Math.Max(MarkupSession.MinimumSize, availableWidth));
        }

        if (pageSize.Height > 0)
        {
            height = Math.Min(height, Math.Max(MarkupSession.MinimumSize, availableHeight));
        }

        return new Rect(markup.Start.X, markup.Start.Y, width, height);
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
            PdfMarkup.MaximumOpacity);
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
            PdfMarkup.MaximumOpacity,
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

    internal static bool TryHitLeader(CalloutMarkup markup, Point pagePoint, out int leader)
    {
        ArgumentNullException.ThrowIfNull(markup);
        for (var index = markup.Leaders.Count - 1; index >= 0; index--)
        {
            if (MarkupSession.Hits(Arrow(markup, markup.Leaders[index]), pagePoint))
            {
                leader = index;
                return true;
            }
        }

        leader = -1;
        return false;
    }

    internal static bool TryHitHandle(CalloutMarkup markup, Point pagePoint, double handleSize, out CalloutGrip grip)
    {
        ArgumentNullException.ThrowIfNull(markup);
        for (var index = markup.Leaders.Count - 1; index >= 0; index--)
        {
            if (HitsHandle(markup, markup.Leaders[index], pagePoint, handleSize))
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

    private static Size Measure(CalloutMarkup markup, double pixelsPerDip, double? maxWidth)
    {
        var formatted = TextMarkupLayout.Create(
            markup.Text,
            markup.FontSize,
            Brushes.Black,
            pixelsPerDip,
            maxWidth,
            null,
            markup.Style);
        return new Size(Math.Max(0, formatted.Width), Math.Max(0, formatted.Height));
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
            PdfMarkup.MaximumOpacity);
        return MarkupSession.TryHitHandle(stub, pagePoint, handleSize, out _);
    }
}
