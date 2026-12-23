namespace PdfViewer;

internal sealed class DocumentSessions : IDisposable
{
    private readonly List<DocumentSession> _items = [];
    private bool _disposed;

    public IReadOnlyList<DocumentSession> Items => _items;

    public void Add(DocumentSession session)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(session);
        _items.Add(session);
    }

    public bool Remove(DocumentSession session)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(session);
        return _items.Remove(session);
    }

    public bool Contains(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return _items.Contains(session);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var session in _items)
        {
            session.Dispose();
        }

        _items.Clear();
    }
}
