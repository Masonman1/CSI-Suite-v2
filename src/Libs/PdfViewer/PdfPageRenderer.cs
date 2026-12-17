using PDFiumCore;

namespace PdfViewer;

internal sealed class PdfPageRenderer : IDisposable
{
    internal const string NoDocument = "No document is open.";

    private PdfMemDocument? _document;
    private bool _disposed;

    public int PageCount { get; private set; }

    public IReadOnlyList<PdfBookmark> Bookmarks { get; private set; } = Array.Empty<PdfBookmark>();

    public void Load(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        CloseDocument();
        var opened = PdfMemDocument.Open(path);
        var transferred = false;
        try
        {
            var bookmarks = PdfOutline.Read(opened.Handle);
            _document = opened;
            transferred = true;
            PageCount = fpdfview.FPDF_GetPageCount(opened.Handle);
            Bookmarks = bookmarks;
        }
        finally
        {
            if (!transferred)
            {
                opened.Dispose();
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        CloseDocument();
    }

    private void CloseDocument()
    {
        if (_document is not null)
        {
            _document.Dispose();
            _document = null;
        }

        PageCount = 0;
        Bookmarks = Array.Empty<PdfBookmark>();
    }

    internal byte[] CopyDocument()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_document is null)
        {
            throw new InvalidOperationException(NoDocument);
        }

        return _document.Bytes.ToArray();
    }
}
