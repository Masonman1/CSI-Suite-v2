using System.Runtime.InteropServices;
using System.Text;

namespace PdfViewer;

internal static class PdfText
{
    public static string Read(Func<IntPtr, ulong, ulong> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        var byteCount = read(IntPtr.Zero, 0);
        if (byteCount <= 2 || byteCount > int.MaxValue)
        {
            return string.Empty;
        }

        var buffer = new byte[byteCount];
        var pin = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        try
        {
            read(pin.AddrOfPinnedObject(), byteCount);
        }
        finally
        {
            pin.Free();
        }

        var textBytes = (int)byteCount - 2;
        if ((textBytes & 1) != 0)
        {
            textBytes--;
        }

        return textBytes <= 0 ? string.Empty : Encoding.Unicode.GetString(buffer, 0, textBytes);
    }
}
