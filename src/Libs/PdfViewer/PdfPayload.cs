using System.Globalization;
using System.IO;
using System.Text;

namespace PdfViewer;

internal static class PdfPayload
{
    public static byte[] Write(byte[] pdf, string entryName, string payloadName, byte[]? payload)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryName);
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadName);
        var document = PdfCrossReference.Open(pdf);
        var catalog = document.Dict(document.Root);
        if (payload is null && catalog.Get(entryName) is null)
        {
            return pdf;
        }

        int? entry = null;
        var objects = new List<PdfObject>();
        if (payload is not null)
        {
            entry = document.Size;
            objects.Add(new PdfObject(entry.Value, ObjectBody(payloadName, payload)));
        }

        objects.Add(new PdfObject(document.Root, Catalog(catalog, entryName, entry)));
        return document.Append(objects);
    }

    public static byte[]? Read(byte[] pdf, string entryName, string payloadName)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryName);
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadName);
        var document = PdfCrossReference.TryOpen(pdf);
        if (document is null)
        {
            return null;
        }

        if (document.Dict(document.Root).Get(entryName) is not PdfRef reference)
        {
            return null;
        }

        if (document.Dict(reference.Number).Get(payloadName) is not PdfRaw raw)
        {
            throw new InvalidDataException("The saved markup is missing.");
        }

        return Decode(raw.Text);
    }

    private static string Catalog(PdfDict catalog, string entryName, int? entry)
    {
        var text = new StringBuilder();
        text.Append("<<");
        foreach (var (name, value) in catalog.Items)
        {
            if (name == entryName)
            {
                continue;
            }

            text.Append(' ');
            text.Append(PdfTokenReader.WriteName(name));
            text.Append(' ');
            text.Append(PdfTokenReader.Write(value));
        }

        if (entry is int number)
        {
            text.Append(' ');
            text.Append(PdfTokenReader.WriteName(entryName));
            text.Append(' ');
            text.Append(number.ToString(CultureInfo.InvariantCulture));
            text.Append(" 0 R");
        }

        text.Append(" >>");
        return text.ToString();
    }

    private static string ObjectBody(string payloadName, byte[] json)
    {
        var text = new StringBuilder();
        text.Append("<< ");
        text.Append(PdfTokenReader.WriteName(payloadName));
        text.Append(' ');
        text.Append(Hex(json));
        text.Append(" >>");
        return text.ToString();
    }

    private static string Hex(byte[] data)
    {
        var text = new StringBuilder(data.Length * 2 + 2);
        text.Append('<');
        foreach (var value in data)
        {
            text.Append(value.ToString("X2", CultureInfo.InvariantCulture));
        }

        text.Append('>');
        return text.ToString();
    }

    private static byte[] Decode(string raw)
    {
        if (raw.Length < 2 || raw[0] != '<' || raw[^1] != '>')
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        var hex = raw.AsSpan(1, raw.Length - 2);
        var bytes = new byte[hex.Length / 2];
        var count = 0;
        var high = -1;
        foreach (var character in hex)
        {
            if (character is ' ' or '\n' or '\r' or '\t' or '\f')
            {
                continue;
            }

            var nibble = HexValue(character);
            if (high < 0)
            {
                high = nibble;
                continue;
            }

            bytes[count++] = (byte)((high << 4) + nibble);
            high = -1;
        }

        if (high >= 0 || count == 0)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        if (count != bytes.Length)
        {
            Array.Resize(ref bytes, count);
        }

        return bytes;
    }

    private static int HexValue(char character)
    {
        if (character is >= '0' and <= '9')
        {
            return character - '0';
        }

        if (character is >= 'A' and <= 'F')
        {
            return character - 'A' + 10;
        }

        if (character is >= 'a' and <= 'f')
        {
            return character - 'a' + 10;
        }

        throw new InvalidDataException("The saved markup is invalid.");
    }
}
