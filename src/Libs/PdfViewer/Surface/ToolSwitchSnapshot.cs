namespace PdfViewer;

internal sealed class ToolSwitchSnapshot
{
    public ToolSwitchSnapshot(SurfaceToolKind basis, SurfaceToolDefaults? active, Task switching)
    {
        ArgumentNullException.ThrowIfNull(switching);
        Base = basis;
        Active = active;
        Kind = active?.Kind ?? basis;
        Switching = switching;
    }

    public SurfaceToolKind Kind { get; }

    public SurfaceToolKind Base { get; }

    public SurfaceToolDefaults? Active { get; }

    public Task Switching { get; }

    public bool Idle => Active is null;
}
