using System.Windows;
using System.Windows.Media;
using Common.Core;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal sealed class SurfaceToolDefaults
{
    private readonly UIPersistence _store;
    private SurfaceStroke? _stroke;
    private SurfaceText? _text;
    private SurfaceCallout? _callout;
    private Color? _highlight;
    private double? _highlightOpacity;

    private SurfaceToolDefaults(UIPersistence store, SurfaceToolKind kind, SurfaceStroke stroke)
    {
        _store = store;
        Kind = kind;
        _stroke = stroke;
    }

    private SurfaceToolDefaults(UIPersistence store, SurfaceToolKind kind, SurfaceText text, SurfaceCallout? callout)
    {
        _store = store;
        Kind = kind;
        _text = text;
        _callout = callout;
    }

    private SurfaceToolDefaults(UIPersistence store, SurfaceToolKind kind)
    {
        _store = store;
        Kind = kind;
    }

    private SurfaceToolDefaults(UIPersistence store, SurfaceToolKind kind, Color highlight, double highlightOpacity)
    {
        _store = store;
        Kind = kind;
        _highlight = highlight;
        _highlightOpacity = highlightOpacity;
    }

    public SurfaceToolKind Kind { get; }

    public bool ShowsStroke => _stroke is not null;

    public bool ShowsText => _text is not null;

    public bool ShowsCallout => _callout is not null;

    public bool ShowsHighlight => _highlight is not null;

    public Color Color
    {
        get
        {
            if (_highlight is Color highlight)
            {
                return highlight;
            }

            return _text?.Color ?? Stroke.Color;
        }
    }

    public double Thickness => Stroke.Thickness;

    public SurfaceStroke Stroke => _stroke ?? throw new InvalidOperationException("The tool has no stroke.");

    public bool Rectangle => Kind == SurfaceToolKind.Cloud && Stroke.Rectangle;

    public SurfaceText Text => _text ?? throw new InvalidOperationException("The tool has no text.");

    public SurfaceCallout Callout => _callout ?? throw new InvalidOperationException("The tool has no callout.");

    public string FontFamily => Text.FontFamily;

    public double FontSize => Text.FontSize;

    public double HighlightOpacity => _highlightOpacity ?? throw new InvalidOperationException("The tool has no highlight.");

    public static async Task<SurfaceToolDefaults> OpenAsync(
        UIPersistence store,
        SurfaceToolKind kind,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (kind is SurfaceToolKind.Stamp or SurfaceToolKind.Crop or SurfaceToolKind.Select or SurfaceToolKind.Hand or SurfaceToolKind.SelectText or SurfaceToolKind.Zoom)
        {
            return new SurfaceToolDefaults(store, kind);
        }

        if (kind == SurfaceToolKind.Highlight)
        {
            var highlight = await SurfaceHighlightDefaults.LoadAsync(store, cancellationToken).ConfigureAwait(false);
            return new SurfaceToolDefaults(store, kind, highlight.Color, highlight.Opacity);
        }

        if (kind is SurfaceToolKind.TextBox or SurfaceToolKind.Typewriter or SurfaceToolKind.Callout)
        {
            var text = await SurfaceTextDefaults.LoadAsync(store, kind, cancellationToken).ConfigureAwait(false);
            SurfaceCallout? callout = null;
            if (kind == SurfaceToolKind.Callout)
            {
                callout = await SurfaceCalloutDefaults.LoadAsync(store, cancellationToken).ConfigureAwait(false);
            }

            return new SurfaceToolDefaults(store, kind, text, callout);
        }

        var stroke = await SurfaceDefaults.LoadAsync(store, kind, cancellationToken).ConfigureAwait(false);
        return new SurfaceToolDefaults(store, kind, stroke);
    }

    public Task SetColorAsync(Color color, CancellationToken cancellationToken = default)
    {
        if (_highlight is not null)
        {
            return SaveHighlightAsync(color, HighlightOpacity, cancellationToken);
        }

        if (_text is SurfaceText text)
        {
            return SetTextAsync(text.FontSize, color, cancellationToken);
        }

        return SetStrokeAsync(color, Stroke.Thickness, cancellationToken);
    }

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "test seam (SurfaceTests).")]
    public Task SetThicknessAsync(double thickness, CancellationToken cancellationToken = default)
    {
        return SetStrokeAsync(Color, thickness, cancellationToken);
    }

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "test seam (SurfaceTests).")]
    public Task SetFontSizeAsync(double fontSize, CancellationToken cancellationToken = default)
    {
        return SetTextAsync(fontSize, Text.Color, cancellationToken);
    }

    public Task SetTextAsync(double fontSize, Color color, CancellationToken cancellationToken = default)
    {
        return SaveTextAsync(
            new SurfaceText
            {
                FontFamily = Text.FontFamily,
                FontSize = fontSize,
                Color = color,
                Bold = Text.Bold,
                Italic = Text.Italic,
                Underline = Text.Underline,
                HorizontalAlignment = Text.HorizontalAlignment,
                VerticalAlignment = Text.VerticalAlignment,
                Fill = Text.Fill,
                FillOpacity = Text.FillOpacity,
                Thickness = Text.Thickness,
                Border = Text.Border
            },
            cancellationToken);
    }

    public Task SetStrokeAsync(Color color, double thickness, CancellationToken cancellationToken = default)
    {
        return SaveStrokeAsync(
            new SurfaceStroke
            {
                Color = color,
                Thickness = thickness,
                Fill = Stroke.Fill,
                FillOpacity = Stroke.FillOpacity,
                Scallop = Stroke.Scallop,
                ArrowSize = Stroke.ArrowSize,
                Invert = Stroke.Invert,
                Rectangle = Stroke.Rectangle
            },
            cancellationToken);
    }

    public Task SetFillAsync(Color fill, double fillOpacity, CancellationToken cancellationToken = default)
    {
        if (_text is SurfaceText text && Kind == SurfaceToolKind.TextBox)
        {
            return SaveTextAsync(
                new SurfaceText
                {
                    FontFamily = text.FontFamily,
                    FontSize = text.FontSize,
                    Color = text.Color,
                    Bold = text.Bold,
                    Italic = text.Italic,
                    Underline = text.Underline,
                    HorizontalAlignment = text.HorizontalAlignment,
                    VerticalAlignment = text.VerticalAlignment,
                    Fill = fill,
                    FillOpacity = fillOpacity,
                    Thickness = text.Thickness,
                    Border = text.Border
                },
                cancellationToken);
        }

        return SaveStrokeAsync(
            new SurfaceStroke
            {
                Color = Stroke.Color,
                Thickness = Stroke.Thickness,
                Fill = fill,
                FillOpacity = fillOpacity,
                Scallop = Stroke.Scallop,
                ArrowSize = Stroke.ArrowSize,
                Invert = Stroke.Invert,
                Rectangle = Stroke.Rectangle
            },
            cancellationToken);
    }

    public Task SetScallopAsync(double scallop, CancellationToken cancellationToken = default)
    {
        return SaveStrokeAsync(
            new SurfaceStroke
            {
                Color = Stroke.Color,
                Thickness = Stroke.Thickness,
                Fill = Stroke.Fill,
                FillOpacity = Stroke.FillOpacity,
                Scallop = scallop,
                ArrowSize = Stroke.ArrowSize,
                Invert = Stroke.Invert,
                Rectangle = Stroke.Rectangle
            },
            cancellationToken);
    }

    public Task SetArrowSizeAsync(double arrowSize, CancellationToken cancellationToken = default)
    {
        return SaveStrokeAsync(
            new SurfaceStroke
            {
                Color = Stroke.Color,
                Thickness = Stroke.Thickness,
                Fill = Stroke.Fill,
                FillOpacity = Stroke.FillOpacity,
                Scallop = Stroke.Scallop,
                ArrowSize = arrowSize,
                Invert = Stroke.Invert,
                Rectangle = Stroke.Rectangle
            },
            cancellationToken);
    }

    public Task SetInvertAsync(bool invert, CancellationToken cancellationToken = default)
    {
        return SaveStrokeAsync(
            new SurfaceStroke
            {
                Color = Stroke.Color,
                Thickness = Stroke.Thickness,
                Fill = Stroke.Fill,
                FillOpacity = Stroke.FillOpacity,
                Scallop = Stroke.Scallop,
                ArrowSize = Stroke.ArrowSize,
                Invert = invert,
                Rectangle = Stroke.Rectangle
            },
            cancellationToken);
    }

    public Task SetRectangleAsync(bool rectangle, CancellationToken cancellationToken = default)
    {
        if (Kind != SurfaceToolKind.Cloud)
        {
            throw new InvalidOperationException("The tool has no rectangle mode.");
        }

        return SaveStrokeAsync(
            new SurfaceStroke
            {
                Color = Stroke.Color,
                Thickness = Stroke.Thickness,
                Fill = Stroke.Fill,
                FillOpacity = Stroke.FillOpacity,
                Scallop = Stroke.Scallop,
                ArrowSize = Stroke.ArrowSize,
                Invert = Stroke.Invert,
                Rectangle = rectangle
            },
            cancellationToken);
    }

    public Task SetTextThicknessAsync(double thickness, CancellationToken cancellationToken = default)
    {
        return SaveTextAsync(
            new SurfaceText
            {
                FontFamily = Text.FontFamily,
                FontSize = Text.FontSize,
                Color = Text.Color,
                Bold = Text.Bold,
                Italic = Text.Italic,
                Underline = Text.Underline,
                HorizontalAlignment = Text.HorizontalAlignment,
                VerticalAlignment = Text.VerticalAlignment,
                Fill = Text.Fill,
                FillOpacity = Text.FillOpacity,
                Thickness = thickness,
                Border = Text.Border
            },
            cancellationToken);
    }

    public Task SetTextBorderAsync(Color border, CancellationToken cancellationToken = default)
    {
        return SaveTextAsync(
            new SurfaceText
            {
                FontFamily = Text.FontFamily,
                FontSize = Text.FontSize,
                Color = Text.Color,
                Bold = Text.Bold,
                Italic = Text.Italic,
                Underline = Text.Underline,
                HorizontalAlignment = Text.HorizontalAlignment,
                VerticalAlignment = Text.VerticalAlignment,
                Fill = Text.Fill,
                FillOpacity = Text.FillOpacity,
                Thickness = Text.Thickness,
                Border = border
            },
            cancellationToken);
    }

    public Task SetTextStyleAsync(
        bool bold,
        bool italic,
        bool underline,
        HorizontalAlignment horizontalAlignment,
        VerticalAlignment verticalAlignment,
        CancellationToken cancellationToken = default)
    {
        return SaveTextAsync(
            new SurfaceText
            {
                FontFamily = Text.FontFamily,
                FontSize = Text.FontSize,
                Color = Text.Color,
                Bold = bold,
                Italic = italic,
                Underline = underline,
                HorizontalAlignment = horizontalAlignment,
                VerticalAlignment = verticalAlignment,
                Fill = Text.Fill,
                FillOpacity = Text.FillOpacity,
                Thickness = Text.Thickness,
                Border = Text.Border
            },
            cancellationToken);
    }

    public Task SetHighlightOpacityAsync(double opacity, CancellationToken cancellationToken = default)
    {
        if (_highlight is not Color color)
        {
            throw new InvalidOperationException("The tool has no highlight.");
        }

        return SaveHighlightAsync(color, opacity, cancellationToken);
    }

    public Task SetCalloutAsync(SurfaceCallout callout, CancellationToken cancellationToken = default)
    {
        if (_callout is null)
        {
            throw new InvalidOperationException("The tool has no callout.");
        }

        return SaveCalloutAsync(callout, cancellationToken);
    }

    private async Task SaveStrokeAsync(SurfaceStroke stroke, CancellationToken cancellationToken)
    {
        await SurfaceDefaults.SaveAsync(_store, Kind, stroke, cancellationToken).ConfigureAwait(false);
        _stroke = stroke;
    }

    private async Task SaveTextAsync(SurfaceText text, CancellationToken cancellationToken)
    {
        await SurfaceTextDefaults.SaveAsync(_store, Kind, text, cancellationToken).ConfigureAwait(false);
        _text = text;
    }

    private async Task SaveHighlightAsync(Color color, double opacity, CancellationToken cancellationToken)
    {
        await SurfaceHighlightDefaults.SaveAsync(_store, color, opacity, cancellationToken).ConfigureAwait(false);
        _highlight = color;
        _highlightOpacity = opacity;
    }

    private async Task SaveCalloutAsync(SurfaceCallout callout, CancellationToken cancellationToken)
    {
        await SurfaceCalloutDefaults.SaveAsync(_store, callout, cancellationToken).ConfigureAwait(false);
        _callout = callout;
    }
}
