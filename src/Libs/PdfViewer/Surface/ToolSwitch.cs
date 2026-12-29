using Common.Core;
using PdfViewer.Surface;

namespace PdfViewer;

internal sealed class ToolSwitch
{
    private readonly UIPersistence _persistence;
    private readonly Action<string> _report;
    private readonly DocumentPaneLayout _layout;
    private SurfaceToolKind _base = SurfaceToolKind.Select;
    private SurfaceToolDefaults? _active;
    private Task _switching = Task.CompletedTask;
    private bool _exiting;
    private bool _keepBox;

    public ToolSwitch(UIPersistence persistence, Action<string> report, DocumentPaneLayout layout)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(layout);
        _persistence = persistence;
        _report = report;
        _layout = layout;
    }

    internal event Action<ToolSwitchSnapshot>? Switched;

    internal event Action<ToolSwitchSnapshot>? ExitedToIdle;

    internal event Action<ToolSwitchSnapshot>? Applied;

    internal SurfaceToolKind Kind => _active?.Kind ?? _base;

    internal SurfaceToolKind Base => _base;

    internal SurfaceToolDefaults? Active => _active;

    internal Task Switching => _switching;

    internal bool Idle => _active is null;

    internal void Subscribe()
    {
        _layout.SplitChanged += OnSplitChanged;
    }

    internal void Unsubscribe()
    {
        _layout.SplitChanged -= OnSplitChanged;
    }

    internal void KeepBox(bool keep)
    {
        _keepBox = keep;
    }

    internal void CompletePropertyChange()
    {
        Applied?.Invoke(Snapshot());
    }

    internal void ExitToIdle()
    {
        if (_exiting)
        {
            return;
        }

        if (_active is null && !ShownMarkupSelectedOrEdited())
        {
            return;
        }

        _exiting = true;
        try
        {
            var keepSelection = KeepsCommittedMarkup(Kind);
            _layout.CommitOpenEditors();
            _layout.EachShown(page => page.Cancel());
            _layout.EachShown(page => page.Stop());
            if (!keepSelection)
            {
                _layout.EachShown(page => page.ClearSelection());
            }

            _active = null;
            ApplyInteraction();
            ExitedToIdle?.Invoke(Snapshot());
        }
        finally
        {
            _exiting = false;
        }
    }

    internal Task<bool> SwitchAsync(SurfaceToolKind kind, Task persisting)
    {
        ArgumentNullException.ThrowIfNull(persisting);
        if (_active is not null && Kind == kind && _switching.IsCompleted)
        {
            return Task.FromResult(true);
        }

        var run = SwitchAfterAsync(_switching, persisting, kind);
        _switching = run;
        return run;
    }

    internal bool KeepsCommittedStroke(SurfaceToolKind kind)
    {
        if (Idle)
        {
            return false;
        }

        if (kind == SurfaceToolKind.Line)
        {
            return SelectedMarkup() is LineMarkup;
        }

        if (kind == SurfaceToolKind.Arrow)
        {
            return SelectedMarkup() is ArrowMarkup;
        }

        if (kind == SurfaceToolKind.Cloud)
        {
            return SelectedMarkup() is CloudMarkup;
        }

        return kind == SurfaceToolKind.Rectangle && SelectedMarkup() is RectangleMarkup;
    }

    internal bool KeepsCommittedBox(SurfaceToolKind kind)
    {
        if (Idle || _layout.CurrentPage() is not PageSurface page || SelectedMarkup() is not IMarkup markup)
        {
            return false;
        }

        if (!page.Layer.Items.Contains(markup))
        {
            return false;
        }

        return (kind == SurfaceToolKind.TextBox && markup is TextBoxMarkup)
            || (kind == SurfaceToolKind.Callout && markup is CalloutMarkup);
    }

    internal bool KeepsCommittedStamp(SurfaceToolKind kind)
    {
        if (Idle || kind != SurfaceToolKind.Stamp || _layout.CurrentPage() is not PageSurface page)
        {
            return false;
        }

        return SelectedMarkup() is StampMarkup markup && page.Layer.Items.Contains(markup);
    }

    internal bool KeepsCommittedBand(SurfaceToolKind kind)
    {
        if (Idle)
        {
            return false;
        }

        if (kind == SurfaceToolKind.Highlight)
        {
            return SelectedMarkup() is HighlightMarkup;
        }

        return kind == SurfaceToolKind.StrikeThrough && SelectedMarkup() is StrikeThroughMarkup;
    }

    internal IMarkup? SelectedMarkup()
    {
        return _layout.CurrentPage()?.Selected;
    }

    private async Task<bool> SwitchAfterAsync(Task previous, Task persisting, SurfaceToolKind kind)
    {
        await previous;
        if (_active is not null && Kind == kind)
        {
            return true;
        }

        await persisting;
        try
        {
            ExitToIdle();
            var active = await SurfaceToolDefaults.OpenAsync(_persistence, kind);
            if (IsBase(kind))
            {
                _base = kind;
            }

            _active = active;
            ApplyInteraction();
            Switched?.Invoke(Snapshot());
            return true;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            _report(ex.Message);
            return false;
        }
    }

    private void OnSplitChanged(object? sender, EventArgs e)
    {
        ApplyInteraction();
    }

    private void ApplyInteraction()
    {
        var markup = !Idle && !IsBase(Kind);
        var hand = !markup && _base == SurfaceToolKind.Hand;
        var select = !markup && _base == SurfaceToolKind.Select;
        var text = !markup && _base == SurfaceToolKind.SelectText;
        var zoom = !markup && _base == SurfaceToolKind.Zoom;
        _layout.ApplyTools(hand, select, text, zoom);
    }

    private bool ShownMarkupSelectedOrEdited()
    {
        var busy = false;
        _layout.EachShown(page =>
        {
            if (page.IsEditing || page.Selected is not null)
            {
                busy = true;
            }
        });
        return busy;
    }

    private bool KeepsCommittedMarkup(SurfaceToolKind kind)
    {
        if (KeepsCommittedStroke(kind))
        {
            return true;
        }

        if (!Idle
            && kind == SurfaceToolKind.Typewriter
            && SelectedMarkup() is TypewriterMarkup markup
            && _layout.CurrentPage() is PageSurface page
            && page.Layer.Items.Contains(markup))
        {
            return true;
        }

        if (KeepsCommittedBox(kind))
        {
            return true;
        }

        if (KeepsCommittedStamp(kind))
        {
            return true;
        }

        return _keepBox
            && SelectedMarkup() is IMarkup kept
            && IsBoxedMarkup(kept)
            && _layout.CurrentPage() is PageSurface textPage
            && textPage.Layer.Items.Contains(kept);
    }

    private static bool IsBoxedMarkup(IMarkup? markup)
    {
        return markup is TextBoxMarkup or CalloutMarkup;
    }

    private static bool IsBase(SurfaceToolKind kind)
    {
        return kind is SurfaceToolKind.Select or SurfaceToolKind.Hand or SurfaceToolKind.SelectText or SurfaceToolKind.Zoom;
    }

    private ToolSwitchSnapshot Snapshot()
    {
        return new ToolSwitchSnapshot(_base, _active, _switching);
    }
}
