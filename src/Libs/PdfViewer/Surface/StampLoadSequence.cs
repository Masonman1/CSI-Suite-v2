namespace PdfViewer;

internal sealed class StampLoadSequence
{
    private int _generation;

    internal int Current => _generation;

    internal int Begin()
    {
        return ++_generation;
    }

    internal bool Apply(
        int load,
        bool closed,
        SurfaceToolKind startedKind,
        DocumentSession? startedSession,
        Task startedSwitching,
        SurfaceToolKind kind,
        DocumentSession? session,
        Task switching)
    {
        ArgumentNullException.ThrowIfNull(startedSwitching);
        ArgumentNullException.ThrowIfNull(switching);
        return !closed
            && load == _generation
            && kind == startedKind
            && ReferenceEquals(session, startedSession)
            && ReferenceEquals(switching, startedSwitching);
    }
}
