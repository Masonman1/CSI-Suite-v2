using Common.Core;

namespace PdfViewer;

internal sealed class ToolSwitch
{
    private readonly UIPersistence _persistence;
    private readonly Func<Task> _persisting;
    private readonly Action _exitToIdle;
    private readonly Action _apply;
    private readonly Action<string> _report;
    private SurfaceToolKind _kind = SurfaceToolKind.Select;
    private SurfaceToolDefaults? _active;
    private Task _switching = Task.CompletedTask;

    public ToolSwitch(
        UIPersistence persistence,
        Func<Task> persisting,
        Action exitToIdle,
        Action apply,
        Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(persisting);
        ArgumentNullException.ThrowIfNull(exitToIdle);
        ArgumentNullException.ThrowIfNull(apply);
        ArgumentNullException.ThrowIfNull(report);
        _persistence = persistence;
        _persisting = persisting;
        _exitToIdle = exitToIdle;
        _apply = apply;
        _report = report;
    }

    internal SurfaceToolKind Kind => _kind;

    internal SurfaceToolDefaults? Active => _active;

    internal Task Switching => _switching;

    internal void Release()
    {
        _active = null;
    }

    internal Task<bool> SwitchAsync(SurfaceToolKind kind)
    {
        var run = SwitchAfterAsync(_switching, _persisting(), kind);
        _switching = run;
        return run;
    }

    private async Task<bool> SwitchAfterAsync(Task previous, Task persisting, SurfaceToolKind kind)
    {
        await previous;
        await persisting;
        try
        {
            _exitToIdle();
            var active = await SurfaceToolDefaults.OpenAsync(_persistence, kind);
            _kind = kind;
            _active = active;
            _apply();
            return true;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            _report(ex.Message);
            return false;
        }
    }
}
