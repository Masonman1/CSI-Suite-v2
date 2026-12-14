using System.IO;
using System.Runtime.InteropServices;
using PDFiumCore;

namespace PdfViewer;

internal static class PdfFileWriter
{
    // fpdf_save.h FPDF_NO_INCREMENTAL. A full write, not an append of the source.
    private const ulong SaveFull = 2;

    public static byte[] SaveCopy(FpdfDocumentT document, string failure)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(failure);
        return Write(writer => fpdf_save.FPDF_SaveAsCopy(document, writer, SaveFull), failure);
    }

    public static byte[] SaveVersion(FpdfDocumentT document, int version, string failure)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(failure);
        return Write(writer => fpdf_save.FPDF_SaveWithVersion(document, writer, SaveFull, version), failure);
    }

    private static byte[] Write(Func<FPDF_FILEWRITE_, int> save, string failure)
    {
        using var stream = new MemoryStream();
        using var writer = new FPDF_FILEWRITE_ { Version = 1 };
        writer.WriteBlock = (_, data, size) =>
        {
            if (data == IntPtr.Zero || size == 0)
            {
                return 1;
            }

            if (size > int.MaxValue)
            {
                return 0;
            }

            var count = (int)size;
            var buffer = new byte[count];
            Marshal.Copy(data, buffer, 0, count);
            stream.Write(buffer, 0, count);
            return 1;
        };

        if (save(writer) == 0)
        {
            throw new InvalidOperationException(failure);
        }

        return stream.ToArray();
    }
}
