using System.IO;
using System.Runtime.InteropServices;
using PDFiumCore;

namespace PdfViewer;

internal sealed class PdfMemDocument : IDisposable
{
    private GCHandle _pin;
    private FpdfDocumentT? _document;

    private PdfMemDocument(FpdfDocumentT document, GCHandle pin, byte[] bytes)
    {
        _document = document;
        _pin = pin;
        Bytes = bytes;
    }

    public FpdfDocumentT Handle => _document ?? throw new ObjectDisposedException(nameof(PdfMemDocument));

    public byte[] Bytes { get; }

    public static PdfMemDocument Open(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        PdfLibrary.EnsureInitialized();
        var pin = GCHandle.Alloc(pdf, GCHandleType.Pinned);
        var transferred = false;
        try
        {
            var document = fpdfview.FPDF_LoadMemDocument(pin.AddrOfPinnedObject(), pdf.Length, null);
            if (document is null)
            {
                throw new InvalidDataException(
                    $"The file is not a readable PDF (PDFium error {fpdfview.FPDF_GetLastError()}).");
            }

            var opened = new PdfMemDocument(document, pin, pdf);
            transferred = true;
            return opened;
        }
        finally
        {
            if (!transferred)
            {
                pin.Free();
            }
        }
    }

    public static PdfMemDocument Open(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path is required.", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("PDF file was not found.", path);
        }

        return Open(File.ReadAllBytes(path));
    }

    public void Dispose()
    {
        var document = _document;
        _document = null;
        try
        {
            if (document is not null)
            {
                fpdfview.FPDF_CloseDocument(document);
            }
        }
        finally
        {
            if (_pin.IsAllocated)
            {
                _pin.Free();
            }
        }
    }
}
