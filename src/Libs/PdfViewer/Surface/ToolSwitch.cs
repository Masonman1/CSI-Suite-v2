using Common.Core;

namespace PdfViewer;

internal sealed class ToolSwitch
{
    private readonly UIPersistence _persistence;
    private readonly Action<string> _report;
    private SurfaceToolKind _kind = SurfaceToolKind.Select;
    private SurfaceToolDefaults? _active;
    private Task _switching = Task.CompletedTask;

    public ToolSwitch(UIPersistence persistence, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(report);
        _persistence = persistence;
        _report = report;
    }

    internal event Action? Switched;

    internal event Action? ExitedToIdle;

    internal SurfaceToolKind Kind => _kind;

    internal SurfaceToolDefaults? Active => _active;

    internal Task Switching => _switching;

    internal void Release()
    {
        _active = null;
    }

    internal Task<bool> SwitchAsync(SurfaceToolKind kind, Task persisting)
    {
        ArgumentNullException.ThrowIfNull(persisting);
        var run = SwitchAfterAsync(_switching, persisting, kind);
        _switching = run;
        return run;
    }

    private async Task<bool> SwitchAfterAsync(Task previous, Task persisting, SurfaceToolKind kind)
    {
        await previous;
        await persisting;
        try
        {
            ExitedToIdle?.Invoke();
            var active = await SurfaceToolDefaults.OpenAsync(_persistence, kind);
            _kind = kind;
            _active = active;
            Switched?.Invoke();
            return true;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            _report(ex.Message);
            return false;
        }
    }
}
