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
        StampLoadStart started,
        bool closed,
        SurfaceToolKind kind,
        DocumentSession? session,
        Task switching)
    {
        ArgumentNullException.ThrowIfNull(started.Switching);
        ArgumentNullException.ThrowIfNull(switching);
        return !closed
            && started.Load == _generation
            && kind == started.Kind
            && ReferenceEquals(session, started.Session)
            && ReferenceEquals(switching, started.Switching);
    }
}
