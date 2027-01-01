using System.Windows;
using System.Windows.Media;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

[SuppressMessage("NDepend", "ND1000:AvoidTypesTooBig", Justification = "single-concern property view owner.")]
internal sealed class SurfacePropertyView
{
    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewHighlight(PageSurface? page, SurfaceToolDefaults? active, out Color color, out double opacity)
    {
        color = default;
        opacity = 0;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is not HighlightMarkup highlight)
            {
                return false;
            }

            color = highlight.Color;
            opacity = highlight.Opacity;
            return true;
        }

        if (active is not SurfaceToolDefaults defaults || !defaults.ShowsHighlight)
        {
            return false;
        }

        if (page is PageSurface surface)
        {
            return surface.TryDisplayedHighlight(defaults, out color, out opacity);
        }

        color = defaults.Color;
        opacity = defaults.HighlightOpacity;
        return true;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewFill(PageSurface? page, SurfaceToolDefaults? active, out Color fill, out double opacity)
    {
        fill = default;
        opacity = 0;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is RectangleMarkup or CloudMarkup)
            {
                var stroke = (StrokeMarkup)selected;
                fill = stroke.Fill;
                opacity = stroke.FillOpacity;
                return true;
            }

            if (selected is TextBoxMarkup box)
            {
                fill = box.Fill;
                opacity = box.FillOpacity;
                return true;
            }

            if (selected is CalloutMarkup callout)
            {
                fill = callout.FillColor;
                opacity = callout.FillOpacity;
                return true;
            }

            return false;
        }

        if (active is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (defaults.Kind is SurfaceToolKind.Rectangle or SurfaceToolKind.Cloud)
        {
            fill = defaults.Stroke.Fill;
            opacity = defaults.Stroke.FillOpacity;
            return true;
        }

        if (defaults.Kind == SurfaceToolKind.TextBox)
        {
            fill = defaults.Text.Fill;
            opacity = defaults.Text.FillOpacity;
            return true;
        }

        if (defaults.ShowsCallout)
        {
            fill = defaults.Callout.Fill;
            opacity = defaults.Callout.FillOpacity;
            return true;
        }

        return false;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewScallop(PageSurface? page, SurfaceToolDefaults? active, out double scallop)
    {
        scallop = 0;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is not CloudMarkup cloud)
            {
                return false;
            }

            scallop = cloud.Scallop;
            return true;
        }

        if (active is not SurfaceToolDefaults defaults || defaults.Kind != SurfaceToolKind.Cloud)
        {
            return false;
        }

        scallop = defaults.Stroke.Scallop;
        return true;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewArrowSize(PageSurface? page, SurfaceToolDefaults? active, out double arrowSize)
    {
        arrowSize = 0;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is not ArrowMarkup arrow)
            {
                return false;
            }

            arrowSize = arrow.ArrowSize;
            return true;
        }

        if (active is not SurfaceToolDefaults defaults || defaults.Kind != SurfaceToolKind.Arrow)
        {
            return false;
        }

        arrowSize = defaults.Stroke.ArrowSize;
        return true;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewCloudRectangle(SurfaceToolDefaults? active, out bool rectangle)
    {
        rectangle = false;
        if (active is not SurfaceToolDefaults defaults || defaults.Kind != SurfaceToolKind.Cloud)
        {
            return false;
        }

        rectangle = defaults.Rectangle;
        return true;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewInvert(PageSurface? page, SurfaceToolDefaults? active, out bool invert)
    {
        invert = false;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is not CloudMarkup cloud)
            {
                return false;
            }

            invert = cloud.Invert;
            return true;
        }

        if (active is not SurfaceToolDefaults defaults || defaults.Kind != SurfaceToolKind.Cloud)
        {
            return false;
        }

        invert = defaults.Stroke.Invert;
        return true;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewTextBorder(PageSurface? page, SurfaceToolDefaults? active, out Color border)
    {
        border = default;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is not TextBoxMarkup box)
            {
                return false;
            }

            border = box.Border;
            return true;
        }

        if (active is not SurfaceToolDefaults defaults || defaults.Kind != SurfaceToolKind.TextBox)
        {
            return false;
        }

        border = defaults.Text.Border;
        return true;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewBorderThickness(PageSurface? page, SurfaceToolDefaults? active, out double thickness)
    {
        thickness = 0;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is TextBoxMarkup box)
            {
                thickness = box.Thickness;
                return true;
            }

            if (selected is CalloutMarkup callout)
            {
                thickness = callout.Thickness;
                return true;
            }

            return false;
        }

        if (active is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (defaults.Kind == SurfaceToolKind.TextBox)
        {
            thickness = defaults.Text.Thickness;
            return true;
        }

        if (defaults.ShowsCallout)
        {
            thickness = defaults.Callout.Thickness;
            return true;
        }

        return false;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool ShowsTypewriterBar(PageSurface? page, SurfaceToolDefaults? active)
    {
        if (Selected(page) is IMarkup selected)
        {
            return selected is TypewriterMarkup;
        }

        return active is SurfaceToolDefaults defaults && defaults.Kind == SurfaceToolKind.Typewriter;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool ShowsTextBoxBar(PageSurface? page, SurfaceToolDefaults? active)
    {
        if (Selected(page) is IMarkup selected)
        {
            return selected is TextBoxMarkup;
        }

        return active is SurfaceToolDefaults defaults && defaults.Kind == SurfaceToolKind.TextBox;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool ShowsShapeBar(PageSurface? page, SurfaceToolDefaults? active)
    {
        if (Selected(page) is IMarkup selected)
        {
            return selected is LineMarkup or ArrowMarkup;
        }

        return active is SurfaceToolDefaults defaults
            && defaults.Kind is SurfaceToolKind.Line or SurfaceToolKind.Arrow;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool ShowsRectCloudBar(PageSurface? page, SurfaceToolDefaults? active)
    {
        if (Selected(page) is IMarkup selected)
        {
            return selected is RectangleMarkup or CloudMarkup;
        }

        return active is SurfaceToolDefaults defaults
            && defaults.Kind is SurfaceToolKind.Rectangle or SurfaceToolKind.Cloud;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool ShowsCalloutBar(PageSurface? page, SurfaceToolDefaults? active)
    {
        if (Selected(page) is IMarkup selected)
        {
            return selected is CalloutMarkup;
        }

        return active is SurfaceToolDefaults defaults && defaults.ShowsCallout;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool ShowsHighlightBar(PageSurface? page, SurfaceToolDefaults? active)
    {
        if (Selected(page) is IMarkup selected)
        {
            return selected is HighlightMarkup;
        }

        return active is SurfaceToolDefaults defaults && defaults.ShowsHighlight;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool ShowsStrikeBar(PageSurface? page, SurfaceToolDefaults? active)
    {
        if (Selected(page) is IMarkup selected)
        {
            return selected is StrikeThroughMarkup;
        }

        return active is SurfaceToolDefaults defaults && defaults.Kind == SurfaceToolKind.StrikeThrough;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewTextStyle(
        PageSurface? page,
        SurfaceToolDefaults? active,
        out bool bold,
        out bool italic,
        out bool underline,
        out HorizontalAlignment horizontal,
        out VerticalAlignment vertical)
    {
        bold = false;
        italic = false;
        underline = false;
        horizontal = SurfaceText.FallbackHorizontalAlignment;
        vertical = SurfaceText.FallbackVerticalAlignment;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is TextBoxMarkup box)
            {
                bold = box.Bold;
                italic = box.Italic;
                underline = box.Underline;
                horizontal = box.HorizontalAlignment;
                vertical = box.VerticalAlignment;
                return true;
            }

            if (selected is TypewriterMarkup typewriter)
            {
                bold = typewriter.Content.Bold;
                italic = typewriter.Content.Italic;
                underline = typewriter.Content.Underline;
                horizontal = typewriter.Content.HorizontalAlignment;
                vertical = typewriter.Content.VerticalAlignment;
                return true;
            }

            if (selected is CalloutMarkup callout)
            {
                bold = callout.Content.Bold;
                italic = callout.Content.Italic;
                underline = callout.Content.Underline;
                horizontal = callout.Content.HorizontalAlignment;
                vertical = callout.Content.VerticalAlignment;
                return true;
            }

            return false;
        }

        if (active is not SurfaceToolDefaults defaults || !defaults.ShowsText)
        {
            return false;
        }

        bold = defaults.Text.Bold;
        italic = defaults.Text.Italic;
        underline = defaults.Text.Underline;
        horizontal = defaults.Text.HorizontalAlignment;
        vertical = defaults.Text.VerticalAlignment;
        return true;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewText(PageSurface? page, SurfaceToolDefaults? active, out double fontSize, out Color color)
    {
        fontSize = 0;
        color = default;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is not ITextEdit text)
            {
                return false;
            }

            fontSize = text.FontSize;
            color = text.Color;
            return true;
        }

        if (active is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (page is PageSurface surface)
        {
            return surface.TryDisplayedText(defaults, out fontSize, out color);
        }

        if (!defaults.ShowsText)
        {
            return false;
        }

        fontSize = defaults.FontSize;
        color = defaults.Color;
        return true;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewCallout(PageSurface? page, SurfaceToolDefaults? active, out double fontSize, out SurfaceCallout callout)
    {
        fontSize = 0;
        callout = default;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is not CalloutMarkup markup)
            {
                return false;
            }

            fontSize = markup.FontSize;
            callout = markup.Appearance;
            return true;
        }

        if (active is not SurfaceToolDefaults defaults || !defaults.ShowsCallout)
        {
            return false;
        }

        if (page is PageSurface surface)
        {
            return surface.TryDisplayedCallout(defaults, out fontSize, out callout);
        }

        fontSize = defaults.FontSize;
        callout = defaults.Callout;
        return true;
    }

    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public bool TryViewStroke(PageSurface? page, SurfaceToolDefaults? active, out Color color, out double thickness)
    {
        color = default;
        thickness = 0;
        if (Selected(page) is IMarkup selected)
        {
            if (selected is not StrokeMarkup markup)
            {
                return false;
            }

            color = markup.Color;
            thickness = markup.Thickness;
            return true;
        }

        if (active is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (page is PageSurface surface)
        {
            return surface.TryDisplayedStroke(defaults, out color, out thickness);
        }

        if (!defaults.ShowsStroke)
        {
            return false;
        }

        color = defaults.Color;
        thickness = defaults.Thickness;
        return true;
    }

    private static IMarkup? Selected(PageSurface? page)
    {
        return page?.Selected;
    }
}
