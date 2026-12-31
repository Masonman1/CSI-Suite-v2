#if DEBUG
using System.Diagnostics;
#endif
using System.IO;
using System.Runtime.InteropServices;
using PDFiumCore;

namespace PdfViewer;

internal sealed class PdfMemDocument : IDisposable
{
    private GCHandle _pin;
    private FpdfDocumentT? _document;

    private PdfMemDocument(FpdfDocumentT document, GCHandle pin)
    {
        _document = document;
        _pin = pin;
    }

    public FpdfDocumentT Handle => _document ?? throw new ObjectDisposedException(nameof(PdfMemDocument));

    public static PdfMemDocument Open(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);
#if DEBUG
        var sink = PageBitmap.StepSink;
        var clock = sink is null ? null : Stopwatch.StartNew();
#endif
        PdfLibrary.EnsureInitialized();
#if DEBUG
        if (clock is not null)
        {
            clock.Stop();
            sink!("PdfLibrary.EnsureInitialized", clock.Elapsed.TotalMilliseconds);
            clock.Restart();
        }
#endif
        var pin = GCHandle.Alloc(pdf, GCHandleType.Pinned);
#if DEBUG
        if (clock is not null)
        {
            clock.Stop();
            sink!("GCHandle.Alloc", clock.Elapsed.TotalMilliseconds);
            clock.Restart();
        }
#endif
        var transferred = false;
        try
        {
            var document = fpdfview.FPDF_LoadMemDocument(pin.AddrOfPinnedObject(), pdf.Length, null);
#if DEBUG
            if (clock is not null)
            {
                clock.Stop();
                sink!("FPDF_LoadMemDocument", clock.Elapsed.TotalMilliseconds);
                clock.Restart();
            }
#endif
            if (document is null)
            {
                throw new InvalidDataException(
                    $"The file is not a readable PDF (PDFium error {fpdfview.FPDF_GetLastError()}).");
            }

            var opened = new PdfMemDocument(document, pin);
            transferred = true;
#if DEBUG
            if (clock is not null)
            {
                clock.Stop();
                sink!("PdfMemDocument construct", clock.Elapsed.TotalMilliseconds);
            }
#endif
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
#if DEBUG
        var sink = PageBitmap.StepSink;
        var clock = sink is null ? null : Stopwatch.StartNew();
#endif
        try
        {
            if (document is not null)
            {
                fpdfview.FPDF_CloseDocument(document);
            }
#if DEBUG
            if (clock is not null)
            {
                clock.Stop();
                sink!("FPDF_CloseDocument", clock.Elapsed.TotalMilliseconds);
                clock.Restart();
            }
#endif
        }
        finally
        {
            if (_pin.IsAllocated)
            {
                _pin.Free();
            }
#if DEBUG
            if (clock is not null)
            {
                clock.Stop();
                sink!("PdfMemDocument pin free", clock.Elapsed.TotalMilliseconds);
            }
#endif
        }
    }
}
