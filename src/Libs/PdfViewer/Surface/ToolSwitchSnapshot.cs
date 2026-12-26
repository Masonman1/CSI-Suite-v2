namespace PdfViewer;

internal sealed class ToolSwitchSnapshot
{
    public ToolSwitchSnapshot(SurfaceToolKind kind, SurfaceToolDefaults? active, Task switching)
    {
        ArgumentNullException.ThrowIfNull(switching);
        Kind = kind;
        Active = active;
        Switching = switching;
    }

    public SurfaceToolKind Kind { get; }

    public SurfaceToolDefaults? Active { get; }

    public Task Switching { get; }

    public bool Idle => Active is null;
}
