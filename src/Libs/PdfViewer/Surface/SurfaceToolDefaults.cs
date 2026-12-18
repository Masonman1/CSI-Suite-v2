using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal sealed class SurfaceToolDefaults
{
    private readonly UIPersistence _store;
    private SurfaceStroke _stroke;

    private SurfaceToolDefaults(UIPersistence store, SurfaceToolKind kind, SurfaceStroke stroke)
    {
        _store = store;
        Kind = kind;
        _stroke = stroke;
    }

    public SurfaceToolKind Kind { get; }

    public bool ShowsStroke => Kind is SurfaceToolKind.Rectangle or SurfaceToolKind.Line;

    public Color Color => _stroke.Color;

    public double Thickness => _stroke.Thickness;

    public SurfaceStroke Stroke => _stroke;

    public static async Task<SurfaceToolDefaults> OpenAsync(
        UIPersistence store,
        SurfaceToolKind kind,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var stroke = await SurfaceDefaults.LoadAsync(store, kind, cancellationToken).ConfigureAwait(false);
        return new SurfaceToolDefaults(store, kind, stroke);
    }

    public Task SetColorAsync(Color color, CancellationToken cancellationToken = default)
    {
        return SetStrokeAsync(color, _stroke.Thickness, cancellationToken);
    }

    public Task SetThicknessAsync(double thickness, CancellationToken cancellationToken = default)
    {
        return SetStrokeAsync(_stroke.Color, thickness, cancellationToken);
    }

    public Task SetStrokeAsync(Color color, double thickness, CancellationToken cancellationToken = default)
    {
        return SaveAsync(new SurfaceStroke(color, thickness), cancellationToken);
    }

    private async Task SaveAsync(SurfaceStroke stroke, CancellationToken cancellationToken)
    {
        await SurfaceDefaults.SaveAsync(_store, Kind, stroke, cancellationToken).ConfigureAwait(false);
        _stroke = stroke;
    }
}
