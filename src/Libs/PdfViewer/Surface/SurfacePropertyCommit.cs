using System.Windows;
using System.Windows.Media;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal sealed class SurfacePropertyCommit
{
    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task HighlightAsync(PageSurface? page, SurfaceToolDefaults? active, Color color)
    {
        if (page?.Selected is HighlightMarkup markup)
        {
            page.UpdateHighlight(markup, color);
            return Task.CompletedTask;
        }

        return active is null ? Task.CompletedTask : active.SetColorAsync(color);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task HighlightOpacityAsync(PageSurface? page, SurfaceToolDefaults? active, double opacity)
    {
        if (page?.Selected is HighlightMarkup markup)
        {
            page.UpdateHighlightOpacity(markup, opacity);
            return Task.CompletedTask;
        }

        return active is null ? Task.CompletedTask : active.SetHighlightOpacityAsync(opacity);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task FillAsync(PageSurface? page, SurfaceToolDefaults? active, Color fill, double opacity)
    {
        if (page?.Selected is IMarkup selected)
        {
            if (selected is CalloutMarkup callout)
            {
                page.UpdateCallout(callout, callout.Appearance.WithFill(fill, opacity));
                return Task.CompletedTask;
            }

            if (selected is TextBoxMarkup box)
            {
                page.UpdateFill(box, fill, opacity);
                return Task.CompletedTask;
            }

            if (selected is RectangleMarkup or CloudMarkup)
            {
                page.UpdateFill((StrokeMarkup)selected, fill, opacity);
            }

            return Task.CompletedTask;
        }

        if (active is null)
        {
            return Task.CompletedTask;
        }

        return active.ShowsCallout
            ? active.SetCalloutAsync(active.Callout.WithFill(fill, opacity))
            : active.SetFillAsync(fill, opacity);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task ScallopAsync(PageSurface? page, SurfaceToolDefaults? active, double scallop)
    {
        if (page?.Selected is CloudMarkup markup)
        {
            page.UpdateScallop(markup, scallop);
            return Task.CompletedTask;
        }

        return active is null ? Task.CompletedTask : active.SetScallopAsync(scallop);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task ArrowSizeAsync(PageSurface? page, SurfaceToolDefaults? active, double arrowSize)
    {
        if (page?.Selected is ArrowMarkup markup)
        {
            page.UpdateArrowSize(markup, arrowSize);
            return Task.CompletedTask;
        }

        return active is null ? Task.CompletedTask : active.SetArrowSizeAsync(arrowSize);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task InvertAsync(PageSurface? page, SurfaceToolDefaults? active, bool invert)
    {
        if (page?.Selected is CloudMarkup markup)
        {
            page.UpdateInvert(markup, invert);
            return Task.CompletedTask;
        }

        return active is null ? Task.CompletedTask : active.SetInvertAsync(invert);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task RectangleAsync(SurfaceToolDefaults? active, bool rectangle)
    {
        if (active is null || active.Kind != SurfaceToolKind.Cloud)
        {
            return Task.CompletedTask;
        }

        return active.SetRectangleAsync(rectangle);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task TextBorderAsync(PageSurface? page, SurfaceToolDefaults? active, Color border)
    {
        if (page?.Selected is TextBoxMarkup box)
        {
            page.UpdateTextBoxBorder(box, border);
            return Task.CompletedTask;
        }

        return active is null || active.Kind != SurfaceToolKind.TextBox
            ? Task.CompletedTask
            : active.SetTextBorderAsync(border);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task BorderThicknessAsync(PageSurface? page, SurfaceToolDefaults? active, double thickness)
    {
        if (page?.Selected is IMarkup selected)
        {
            if (selected is CalloutMarkup callout)
            {
                page.UpdateCallout(callout, callout.Appearance.WithThickness(thickness));
                return Task.CompletedTask;
            }

            if (selected is TextBoxMarkup box)
            {
                page.UpdateTextBoxThickness(box, thickness);
            }

            return Task.CompletedTask;
        }

        if (active is null)
        {
            return Task.CompletedTask;
        }

        return active.ShowsCallout
            ? active.SetCalloutAsync(active.Callout.WithThickness(thickness))
            : active.SetTextThicknessAsync(thickness);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task TextStyleAsync(
        PageSurface? page,
        SurfaceToolDefaults? active,
        bool bold,
        bool italic,
        bool underline,
        HorizontalAlignment horizontal,
        VerticalAlignment vertical)
    {
        if (page?.Selected is ITextEdit markup)
        {
            page.UpdateTextStyle(markup, bold, italic, underline, horizontal, vertical);
            return Task.CompletedTask;
        }

        return active is null
            ? Task.CompletedTask
            : active.SetTextStyleAsync(bold, italic, underline, horizontal, vertical);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task StrokeAsync(PageSurface? page, SurfaceToolDefaults? active, Color color, double thickness)
    {
        if (page?.Selected is StrokeMarkup markup)
        {
            page.UpdateStroke(markup, color, thickness);
            return Task.CompletedTask;
        }

        return active is null ? Task.CompletedTask : active.SetStrokeAsync(color, thickness);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task TextAsync(PageSurface? page, SurfaceToolDefaults? active, double fontSize, Color color)
    {
        if (page?.Selected is ITextEdit markup)
        {
            page.UpdateText(markup, fontSize, color);
            return Task.CompletedTask;
        }

        return active is null ? Task.CompletedTask : active.SetTextAsync(fontSize, color);
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public Task CalloutAsync(PageSurface? page, SurfaceToolDefaults? active, SurfaceCallout appearance)
    {
        if (page?.Selected is CalloutMarkup markup)
        {
            page.UpdateCallout(markup, appearance);
            return Task.CompletedTask;
        }

        return active is null ? Task.CompletedTask : active.SetCalloutAsync(appearance);
    }
}
