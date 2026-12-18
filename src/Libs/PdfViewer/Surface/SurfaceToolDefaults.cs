using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal sealed class SurfaceToolDefaults
{
    private readonly UIPersistence _store;
    private SurfaceStroke? _stroke;
    private SurfaceText? _text;
    private SurfaceCallout? _callout;
    private Color? _highlight;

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

    private SurfaceToolDefaults(UIPersistence store, SurfaceToolKind kind, Color highlight)
    {
        _store = store;
        Kind = kind;
        _highlight = highlight;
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

    public SurfaceText Text => _text ?? throw new InvalidOperationException("The tool has no text.");

    public SurfaceCallout Callout => _callout ?? throw new InvalidOperationException("The tool has no callout.");

    public string FontFamily => Text.FontFamily;

    public double FontSize => Text.FontSize;

    public static async Task<SurfaceToolDefaults> OpenAsync(
        UIPersistence store,
        SurfaceToolKind kind,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (kind is SurfaceToolKind.Stamp or SurfaceToolKind.Select or SurfaceToolKind.Hand)
        {
            return new SurfaceToolDefaults(store, kind);
        }

        if (kind == SurfaceToolKind.Highlight)
        {
            var highlight = await SurfaceHighlightDefaults.LoadAsync(store, cancellationToken).ConfigureAwait(false);
            return new SurfaceToolDefaults(store, kind, highlight);
        }

        if (kind is SurfaceToolKind.TextBox or SurfaceToolKind.Typewriter or SurfaceToolKind.Callout)
        {
            var text = await SurfaceTextDefaults.LoadAsync(store, cancellationToken).ConfigureAwait(false);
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
            return SaveHighlightAsync(color, cancellationToken);
        }

        if (_text is SurfaceText text)
        {
            return SetTextAsync(text.FontSize, color, cancellationToken);
        }

        return SetStrokeAsync(color, Stroke.Thickness, cancellationToken);
    }

    public Task SetThicknessAsync(double thickness, CancellationToken cancellationToken = default)
    {
        return SetStrokeAsync(Color, thickness, cancellationToken);
    }

    public Task SetFontSizeAsync(double fontSize, CancellationToken cancellationToken = default)
    {
        return SetTextAsync(fontSize, Text.Color, cancellationToken);
    }

    public Task SetTextAsync(double fontSize, Color color, CancellationToken cancellationToken = default)
    {
        return SaveTextAsync(new SurfaceText(Text.FontFamily, fontSize, color), cancellationToken);
    }

    public Task SetStrokeAsync(Color color, double thickness, CancellationToken cancellationToken = default)
    {
        return SaveStrokeAsync(new SurfaceStroke(color, thickness), cancellationToken);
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
        await SurfaceTextDefaults.SaveAsync(_store, text, cancellationToken).ConfigureAwait(false);
        _text = text;
    }

    private async Task SaveHighlightAsync(Color color, CancellationToken cancellationToken)
    {
        await SurfaceHighlightDefaults.SaveAsync(_store, color, cancellationToken).ConfigureAwait(false);
        _highlight = color;
    }

    private async Task SaveCalloutAsync(SurfaceCallout callout, CancellationToken cancellationToken)
    {
        await SurfaceCalloutDefaults.SaveAsync(_store, callout, cancellationToken).ConfigureAwait(false);
        _callout = callout;
    }
}
