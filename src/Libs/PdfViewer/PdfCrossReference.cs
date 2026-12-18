using System.Globalization;
using System.IO;
using System.Text;

namespace PdfViewer;

internal readonly record struct PdfObject(int Number, string Body);

internal sealed class PdfCrossReference
{
    private readonly byte[] _data;
    private readonly Dictionary<int, int> _offsets;
    private readonly Dictionary<int, PdfValue> _cache = new();
    private readonly PdfDict _trailer;
    private readonly int _startxref;

    private PdfCrossReference(byte[] data, Dictionary<int, int> offsets, PdfDict trailer, int startxref)
    {
        _data = data;
        _offsets = offsets;
        _trailer = trailer;
        _startxref = startxref;
    }

    public int Size => Integer(_trailer, "Size");

    public int Root => Reference(_trailer, "Root");

    public static PdfCrossReference Open(byte[] data)
    {
        var start = Last(data, "startxref"u8);
        if (start < 0)
        {
            throw new InvalidOperationException("PDFium saved a document that has no cross-reference table.");
        }

        var cursor = new PdfTokenReader(data, start + "startxref".Length);
        var xref = cursor.ReadInt();
        cursor = new PdfTokenReader(data, xref);
        cursor.Skip();
        if (!cursor.TryKeyword("xref"))
        {
            throw new InvalidOperationException("PDFium saved a document that has no classic cross-reference table.");
        }

        var offsets = new Dictionary<int, int>();
        while (true)
        {
            cursor.Skip();
            if (cursor.TryKeyword("trailer"))
            {
                break;
            }

            var first = cursor.ReadInt();
            var count = cursor.ReadInt();
            for (var i = 0; i < count; i++)
            {
                var offset = cursor.ReadInt();
                cursor.ReadInt();
                var use = cursor.ReadKeyword();
                if (use == "n")
                {
                    offsets[first + i] = offset;
                }
                else
                {
                    offsets.Remove(first + i);
                }
            }
        }

        if (cursor.ReadValue() is not PdfDict trailer)
        {
            throw new InvalidOperationException("PDFium saved a document that has no trailer.");
        }

        return new PdfCrossReference(data, offsets, trailer, xref);
    }

    public static PdfCrossReference? TryOpen(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (!HasClassicXref(data))
        {
            return null;
        }

        try
        {
            return Open(data);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public byte[] Append(IReadOnlyList<PdfObject> objects)
    {
        using var output = new MemoryStream();
        output.Write(_data);
        if (_data.Length == 0 || _data[^1] != (byte)'\n')
        {
            output.WriteByte((byte)'\n');
        }

        var entries = new List<(int Number, long Offset)>(objects.Count);
        foreach (var item in objects)
        {
            var offset = output.Length;
            var body = Encoding.Latin1.GetBytes($"{item.Number} 0 obj\n{item.Body}\nendobj\n");
            output.Write(body);
            entries.Add((item.Number, offset));
        }

        var xref = output.Length;
        var trailer = Trailer(objects);
        var table = new StringBuilder();
        table.Append("xref\n");
        entries.Sort((left, right) => left.Number.CompareTo(right.Number));
        var index = 0;
        while (index < entries.Count)
        {
            var start = entries[index].Number;
            var end = index;
            while (end + 1 < entries.Count && entries[end + 1].Number == entries[end].Number + 1)
            {
                end++;
            }

            table.Append(start);
            table.Append(' ');
            table.Append(end - index + 1);
            table.Append('\n');
            for (var entry = index; entry <= end; entry++)
            {
                table.Append(entries[entry].Offset.ToString("D10", CultureInfo.InvariantCulture));
                table.Append(" 00000 n \n");
            }

            index = end + 1;
        }

        table.Append("trailer\n");
        table.Append(trailer);
        table.Append("\nstartxref\n");
        table.Append(xref);
        table.Append("\n%%EOF\n");
        var suffix = Encoding.Latin1.GetBytes(table.ToString());
        output.Write(suffix);
        return output.ToArray();
    }

    public PdfDict Dict(int number)
    {
        if (Load(number) is not PdfDict dict)
        {
            throw new InvalidOperationException($"PDF object {number} is not a dictionary.");
        }

        return dict;
    }

    public PdfValue? Dereference(PdfValue? value)
    {
        if (value is PdfRef reference)
        {
            return Load(reference.Number);
        }

        return value;
    }

    public static int Reference(PdfDict dict, string name)
    {
        if (dict.Get(name) is not PdfRef reference)
        {
            throw new InvalidOperationException($"The PDF dictionary has no {name} reference.");
        }

        return reference.Number;
    }

    private string Trailer(IReadOnlyList<PdfObject> objects)
    {
        var size = Size;
        foreach (var item in objects)
        {
            size = Math.Max(size, item.Number + 1);
        }

        var text = new StringBuilder();
        text.Append("<<");
        foreach (var (name, value) in _trailer.Items)
        {
            if (name is "Size" or "Prev")
            {
                continue;
            }

            text.Append(' ');
            text.Append(PdfTokenReader.WriteName(name));
            text.Append(' ');
            text.Append(PdfTokenReader.Write(value));
        }

        text.Append(" /Size ");
        text.Append(size);
        text.Append(" /Prev ");
        text.Append(_startxref);
        text.Append(" >>");
        return text.ToString();
    }

    private PdfValue Load(int number)
    {
        if (_cache.TryGetValue(number, out var cached))
        {
            return cached;
        }

        if (!_offsets.TryGetValue(number, out var offset))
        {
            throw new InvalidOperationException($"PDF object {number} is not in the cross-reference table.");
        }

        var cursor = new PdfTokenReader(_data, offset);
        cursor.ReadInt();
        cursor.ReadInt();
        cursor.Expect("obj");
        var value = cursor.ReadValue();
        _cache[number] = value;
        return value;
    }

    private static int Integer(PdfDict dict, string name)
    {
        if (dict.Get(name) is not PdfNumber number
            || !int.TryParse(number.Raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidOperationException($"The PDF trailer has no {name} entry.");
        }

        return value;
    }

    private static bool HasClassicXref(byte[] data)
    {
        var start = Last(data, "startxref"u8);
        if (start < 0)
        {
            return false;
        }

        var index = start + "startxref".Length;
        while (index < data.Length && IsXrefSpace(data[index]))
        {
            index++;
        }

        var end = index;
        while (end < data.Length && data[end] is >= (byte)'0' and <= (byte)'9')
        {
            end++;
        }

        if (end == index
            || !int.TryParse(
                Encoding.Latin1.GetString(data, index, end - index),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var offset)
            || offset < 0
            || offset >= data.Length)
        {
            return false;
        }

        return new PdfTokenReader(data, offset).TryKeyword("xref");
    }

    private static bool IsXrefSpace(byte value)
    {
        return value is 0 or 9 or 10 or 12 or 13 or 32;
    }

    private static int Last(byte[] data, ReadOnlySpan<byte> pattern)
    {
        for (var i = data.Length - pattern.Length; i >= 0; i--)
        {
            if (data.AsSpan(i, pattern.Length).SequenceEqual(pattern))
            {
                return i;
            }
        }

        return -1;
    }
}
