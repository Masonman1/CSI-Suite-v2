using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using PDFiumCore;

namespace PdfViewer;

internal static class PdfOutlineWriter
{
    private const ulong SaveFull = 2;
    private const int Pdf14 = 14;

    public static byte[] Write(byte[] pdf, IReadOnlyList<PdfBookmark> bookmarks)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(bookmarks);
        var normalized = Normalize(pdf);
        var document = PdfFile.Open(normalized);
        var pages = document.Pages();
        var outline = OutlineObjects(bookmarks, pages, document.Size);
        var catalog = document.Catalog(outline.Root);
        var objects = new List<PdfObject>(outline.Objects.Count + 1);
        objects.AddRange(outline.Objects);
        objects.Add(new PdfObject(document.Root, catalog));
        return document.Append(objects);
    }

    private static byte[] Normalize(byte[] pdf)
    {
        PdfLibrary.EnsureInitialized();
        var pin = GCHandle.Alloc(pdf, GCHandleType.Pinned);
        FpdfDocumentT? document = null;
        try
        {
            document = fpdfview.FPDF_LoadMemDocument(pin.AddrOfPinnedObject(), pdf.Length, null);
            if (document is null)
            {
                throw new InvalidDataException(
                    $"The file is not a readable PDF (PDFium error {fpdfview.FPDF_GetLastError()}).");
            }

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

            if (fpdf_save.FPDF_SaveWithVersion(document, writer, SaveFull, Pdf14) == 0)
            {
                throw new InvalidOperationException("PDFium could not save the document.");
            }

            return stream.ToArray();
        }
        finally
        {
            if (document is not null)
            {
                fpdfview.FPDF_CloseDocument(document);
            }

            pin.Free();
        }
    }

    private static Outline OutlineObjects(
        IReadOnlyList<PdfBookmark> bookmarks,
        IReadOnlyList<int> pages,
        int nextNumber)
    {
        if (bookmarks.Count == 0)
        {
            return new Outline(null, Array.Empty<PdfObject>());
        }

        var root = nextNumber++;
        var items = new List<Item>();
        foreach (var bookmark in bookmarks)
        {
            items.Add(Build(bookmark, root, pages, ref nextNumber));
        }

        var objects = new List<PdfObject>();
        WriteItems(items, objects);
        objects.Add(new PdfObject(root, RootDictionary(items)));
        return new Outline(root, objects);
    }

    private static Item Build(PdfBookmark bookmark, int parent, IReadOnlyList<int> pages, ref int nextNumber)
    {
        var number = nextNumber++;
        var children = new List<Item>(bookmark.Children.Count);
        foreach (var child in bookmark.Children)
        {
            children.Add(Build(child, number, pages, ref nextNumber));
        }

        int? page = null;
        if (bookmark.Page is int pageNumber)
        {
            if (pageNumber < 1 || pageNumber > pages.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(bookmark));
            }

            page = pages[pageNumber - 1];
        }

        return new Item(number, parent, bookmark.Title, page, children);
    }

    private static void WriteItems(IReadOnlyList<Item> items, List<PdfObject> objects)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            objects.Add(new PdfObject(item.Number, ItemDictionary(item, items, i)));
            WriteItems(item.Children, objects);
        }
    }

    private static string RootDictionary(IReadOnlyList<Item> items)
    {
        var text = new StringBuilder();
        text.Append("<< /Type /Outlines /First ");
        text.Append(items[0].Number);
        text.Append(" 0 R /Last ");
        text.Append(items[^1].Number);
        text.Append(" 0 R /Count ");
        text.Append(Count(items));
        text.Append(" >>");
        return text.ToString();
    }

    private static string ItemDictionary(Item item, IReadOnlyList<Item> siblings, int index)
    {
        var text = new StringBuilder();
        text.Append("<< /Title ");
        text.Append(Title(item.Title));
        text.Append(" /Parent ");
        text.Append(item.Parent);
        text.Append(" 0 R");
        if (index > 0)
        {
            text.Append(" /Prev ");
            text.Append(siblings[index - 1].Number);
            text.Append(" 0 R");
        }

        if (index + 1 < siblings.Count)
        {
            text.Append(" /Next ");
            text.Append(siblings[index + 1].Number);
            text.Append(" 0 R");
        }

        if (item.Children.Count > 0)
        {
            text.Append(" /First ");
            text.Append(item.Children[0].Number);
            text.Append(" 0 R /Last ");
            text.Append(item.Children[^1].Number);
            text.Append(" 0 R /Count ");
            text.Append(Count(item.Children));
        }

        if (item.Page is int page)
        {
            text.Append(" /Dest [");
            text.Append(page);
            text.Append(" 0 R /Fit]");
        }

        text.Append(" >>");
        return text.ToString();
    }

    private static int Count(IReadOnlyList<Item> items)
    {
        var count = 0;
        foreach (var item in items)
        {
            count += 1 + Count(item.Children);
        }

        return count;
    }

    private static string Title(string title)
    {
        if (title.Length == 0)
        {
            return "()";
        }

        var bytes = Encoding.BigEndianUnicode.GetBytes(title);
        var text = new StringBuilder(bytes.Length * 2 + 6);
        text.Append("<FEFF");
        foreach (var value in bytes)
        {
            text.Append(value.ToString("X2", CultureInfo.InvariantCulture));
        }

        text.Append('>');
        return text.ToString();
    }

    private readonly record struct Outline(int? Root, IReadOnlyList<PdfObject> Objects);

    private readonly record struct PdfObject(int Number, string Body);

    private sealed class Item
    {
        public Item(int number, int parent, string title, int? page, List<Item> children)
        {
            Number = number;
            Parent = parent;
            Title = title;
            Page = page;
            Children = children;
        }

        public int Number { get; }

        public int Parent { get; }

        public string Title { get; }

        public int? Page { get; }

        public List<Item> Children { get; }
    }

    private sealed class PdfFile
    {
        private readonly byte[] _data;
        private readonly Dictionary<int, int> _offsets;
        private readonly Dictionary<int, PdfValue> _cache = new();
        private readonly PdfDict _trailer;
        private readonly int _startxref;

        private PdfFile(byte[] data, Dictionary<int, int> offsets, PdfDict trailer, int startxref)
        {
            _data = data;
            _offsets = offsets;
            _trailer = trailer;
            _startxref = startxref;
        }

        public int Size => Integer(_trailer, "Size");

        public int Root => Reference(_trailer, "Root");

        public static PdfFile Open(byte[] data)
        {
            var start = Last(data, "startxref"u8);
            if (start < 0)
            {
                throw new InvalidOperationException("PDFium saved a document that has no cross-reference table.");
            }

            var cursor = new Cursor(data, start + "startxref".Length);
            var xref = cursor.ReadInt();
            cursor = new Cursor(data, xref);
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

            return new PdfFile(data, offsets, trailer, xref);
        }

        public IReadOnlyList<int> Pages()
        {
            var catalog = Dict(Root);
            var pages = new List<int>();
            Walk(Reference(catalog, "Pages"), pages);
            return pages;
        }

        public string Catalog(int? outlines)
        {
            var catalog = Dict(Root);
            var text = new StringBuilder();
            text.Append("<<");
            foreach (var (name, value) in catalog.Items)
            {
                if (name == "Outlines")
                {
                    continue;
                }

                text.Append(' ');
                text.Append(WriteName(name));
                text.Append(' ');
                text.Append(Write(value));
            }

            if (outlines is int root)
            {
                text.Append(" /Outlines ");
                text.Append(root);
                text.Append(" 0 R");
            }

            text.Append(" >>");
            return text.ToString();
        }

        public byte[] Append(IReadOnlyList<PdfObject> objects)
        {
            var output = new MemoryStream();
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
                text.Append(WriteName(name));
                text.Append(' ');
                text.Append(Write(value));
            }

            text.Append(" /Size ");
            text.Append(size);
            text.Append(" /Prev ");
            text.Append(_startxref);
            text.Append(" >>");
            return text.ToString();
        }

        private void Walk(int number, List<int> pages)
        {
            var node = Dict(number);
            if (Name(node, "Type") == "Page")
            {
                pages.Add(number);
                return;
            }

            if (Dereference(node.Get("Kids")) is not PdfArray kids)
            {
                throw new InvalidOperationException("PDFium saved a document with an unreadable page tree.");
            }

            foreach (var kid in kids.Items)
            {
                if (kid is not PdfRef child)
                {
                    throw new InvalidOperationException("PDFium saved a document with an unreadable page tree.");
                }

                Walk(child.Number, pages);
            }
        }

        private PdfDict Dict(int number)
        {
            if (Load(number) is not PdfDict dict)
            {
                throw new InvalidOperationException($"PDF object {number} is not a dictionary.");
            }

            return dict;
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

            var cursor = new Cursor(_data, offset);
            cursor.ReadInt();
            cursor.ReadInt();
            cursor.Expect("obj");
            var value = cursor.ReadValue();
            _cache[number] = value;
            return value;
        }

        private PdfValue? Dereference(PdfValue? value)
        {
            if (value is PdfRef reference)
            {
                return Load(reference.Number);
            }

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

        private static int Reference(PdfDict dict, string name)
        {
            if (dict.Get(name) is not PdfRef reference)
            {
                throw new InvalidOperationException($"The PDF dictionary has no {name} reference.");
            }

            return reference.Number;
        }

        private static string? Name(PdfDict dict, string name)
        {
            return dict.Get(name) is PdfName value ? value.Text : null;
        }

        private static string Write(PdfValue value)
        {
            return value switch
            {
                PdfName name => WriteName(name.Text),
                PdfNumber number => number.Raw,
                PdfWord word => word.Text,
                PdfRaw raw => raw.Text,
                PdfRef reference => $"{reference.Number} {reference.Generation} R",
                PdfArray array => WriteArray(array),
                PdfDict dict => WriteDict(dict),
                _ => throw new InvalidOperationException("The PDF catalog contains an unsupported value.")
            };
        }

        private static string WriteArray(PdfArray array)
        {
            var text = new StringBuilder();
            text.Append('[');
            foreach (var item in array.Items)
            {
                text.Append(' ');
                text.Append(Write(item));
            }

            text.Append(" ]");
            return text.ToString();
        }

        private static string WriteDict(PdfDict dict)
        {
            var text = new StringBuilder();
            text.Append("<<");
            foreach (var (name, value) in dict.Items)
            {
                text.Append(' ');
                text.Append(WriteName(name));
                text.Append(' ');
                text.Append(Write(value));
            }

            text.Append(" >>");
            return text.ToString();
        }

        private static string WriteName(string text)
        {
            var name = new StringBuilder();
            name.Append('/');
            foreach (var character in text)
            {
                if (character is >= (char)33 and <= (char)126 && !IsDelimiter((byte)character) && character != '#')
                {
                    name.Append(character);
                }
                else
                {
                    name.Append('#');
                    name.Append(((byte)character).ToString("X2", CultureInfo.InvariantCulture));
                }
            }

            return name.ToString();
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

        private static bool IsDelimiter(byte value)
        {
            return value is (byte)'(' or (byte)')' or (byte)'<' or (byte)'>' or (byte)'[' or (byte)']'
                or (byte)'{' or (byte)'}' or (byte)'/' or (byte)'%';
        }
    }

    private abstract class PdfValue;

    private sealed class PdfName : PdfValue
    {
        public PdfName(string text)
        {
            Text = text;
        }

        public string Text { get; }
    }

    private sealed class PdfNumber : PdfValue
    {
        public PdfNumber(string raw)
        {
            Raw = raw;
        }

        public string Raw { get; }
    }

    private sealed class PdfWord : PdfValue
    {
        public PdfWord(string text)
        {
            Text = text;
        }

        public string Text { get; }
    }

    private sealed class PdfRaw : PdfValue
    {
        public PdfRaw(string text)
        {
            Text = text;
        }

        public string Text { get; }
    }

    private sealed class PdfRef : PdfValue
    {
        public PdfRef(int number, int generation)
        {
            Number = number;
            Generation = generation;
        }

        public int Number { get; }

        public int Generation { get; }
    }

    private sealed class PdfArray : PdfValue
    {
        public List<PdfValue> Items { get; } = new();
    }

    private sealed class PdfDict : PdfValue
    {
        public List<(string Name, PdfValue Value)> Items { get; } = new();

        public PdfValue? Get(string name)
        {
            PdfValue? value = null;
            foreach (var (itemName, item) in Items)
            {
                if (itemName == name)
                {
                    value = item;
                }
            }

            return value;
        }
    }

    private sealed class Cursor
    {
        private readonly byte[] _data;
        private int _index;

        public Cursor(byte[] data, int index)
        {
            _data = data;
            _index = index;
        }

        public PdfValue ReadValue()
        {
            Skip();
            if (_index >= _data.Length)
            {
                throw new InvalidOperationException("The PDF value ended early.");
            }

            var current = _data[_index];
            if (current == (byte)'/')
            {
                return new PdfName(ReadName());
            }

            if (current == (byte)'(')
            {
                return ReadLiteral();
            }

            if (current == (byte)'<')
            {
                if (Peek((byte)'<'))
                {
                    return ReadDict();
                }

                return ReadHex();
            }

            if (current == (byte)'[')
            {
                return ReadArray();
            }

            if (current is (byte)'+' or (byte)'-' or (byte)'.' || IsDigit(current))
            {
                return ReadNumberOrRef();
            }

            var word = ReadKeyword();
            if (word is "true" or "false" or "null")
            {
                return new PdfWord(word);
            }

            throw new InvalidOperationException($"The PDF value {word} is unsupported.");
        }

        public void Expect(string keyword)
        {
            if (!TryKeyword(keyword))
            {
                throw new InvalidOperationException($"Expected {keyword} in the saved PDF.");
            }
        }

        public bool TryKeyword(string keyword)
        {
            var mark = _index;
            Skip();
            if (!StartsWith(keyword) || IsNameByte(Next(keyword.Length)))
            {
                _index = mark;
                return false;
            }

            _index += keyword.Length;
            return true;
        }

        public string ReadKeyword()
        {
            Skip();
            var start = _index;
            if (_index >= _data.Length || !IsLetter(_data[_index]))
            {
                throw new InvalidOperationException("Expected a PDF keyword.");
            }

            while (_index < _data.Length && IsLetter(_data[_index]))
            {
                _index++;
            }

            return Slice(start, _index);
        }

        public int ReadInt()
        {
            Skip();
            var raw = ReadNumber();
            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                throw new InvalidOperationException("Expected an integer in the saved PDF.");
            }

            return value;
        }

        public void Skip()
        {
            while (true)
            {
                while (_index < _data.Length && IsSpace(_data[_index]))
                {
                    _index++;
                }

                if (_index >= _data.Length || _data[_index] != (byte)'%')
                {
                    return;
                }

                while (_index < _data.Length && _data[_index] is not (byte)'\n' and not (byte)'\r')
                {
                    _index++;
                }
            }
        }

        private PdfValue ReadNumberOrRef()
        {
            var raw = ReadNumber();
            var mark = _index;
            Skip();
            if (IsInteger(raw) && TryInteger(out var generation))
            {
                Skip();
                if (TryKeyword("R"))
                {
                    return new PdfRef(int.Parse(raw, CultureInfo.InvariantCulture), generation);
                }
            }

            _index = mark;
            return new PdfNumber(raw);
        }

        private bool TryInteger(out int value)
        {
            var mark = _index;
            Skip();
            if (_index >= _data.Length || (!IsDigit(_data[_index]) && _data[_index] is not (byte)'+' and not (byte)'-'))
            {
                _index = mark;
                value = 0;
                return false;
            }

            var raw = ReadNumber();
            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                _index = mark;
                return false;
            }

            return true;
        }

        private string ReadNumber()
        {
            var start = _index;
            if (_index < _data.Length && _data[_index] is (byte)'+' or (byte)'-')
            {
                _index++;
            }

            var digits = false;
            while (_index < _data.Length && IsDigit(_data[_index]))
            {
                digits = true;
                _index++;
            }

            if (_index < _data.Length && _data[_index] == (byte)'.')
            {
                _index++;
                while (_index < _data.Length && IsDigit(_data[_index]))
                {
                    digits = true;
                    _index++;
                }
            }

            if (!digits)
            {
                throw new InvalidOperationException("Expected a PDF number.");
            }

            if (_index < _data.Length && _data[_index] is (byte)'e' or (byte)'E')
            {
                var mark = _index;
                _index++;
                if (_index < _data.Length && _data[_index] is (byte)'+' or (byte)'-')
                {
                    _index++;
                }

                var exponent = false;
                while (_index < _data.Length && IsDigit(_data[_index]))
                {
                    exponent = true;
                    _index++;
                }

                if (!exponent)
                {
                    _index = mark;
                }
            }

            return Slice(start, _index);
        }

        private PdfDict ReadDict()
        {
            _index += 2;
            var dict = new PdfDict();
            while (true)
            {
                Skip();
                if (StartsWith(">>"))
                {
                    _index += 2;
                    return dict;
                }

                if (_index >= _data.Length || _data[_index] != (byte)'/')
                {
                    throw new InvalidOperationException("The PDF dictionary ended early.");
                }

                var name = ReadName();
                var value = ReadValue();
                dict.Items.Add((name, value));
            }
        }

        private PdfArray ReadArray()
        {
            _index++;
            var array = new PdfArray();
            while (true)
            {
                Skip();
                if (_index < _data.Length && _data[_index] == (byte)']')
                {
                    _index++;
                    return array;
                }

                array.Items.Add(ReadValue());
            }
        }

        private string ReadName()
        {
            if (_index >= _data.Length || _data[_index] != (byte)'/')
            {
                throw new InvalidOperationException("Expected a PDF name.");
            }

            _index++;
            var text = new StringBuilder();
            while (_index < _data.Length && !IsSpace(_data[_index]) && !IsDelimiter(_data[_index]))
            {
                var current = _data[_index++];
                if (current == (byte)'#' && _index + 1 < _data.Length && IsHex(_data[_index]) && IsHex(_data[_index + 1]))
                {
                    text.Append((char)Convert.ToInt32(Slice(_index, _index + 2), 16));
                    _index += 2;
                }
                else
                {
                    text.Append((char)current);
                }
            }

            return text.ToString();
        }

        private PdfRaw ReadLiteral()
        {
            var start = _index;
            _index++;
            var depth = 1;
            while (_index < _data.Length && depth > 0)
            {
                var current = _data[_index++];
                if (current == (byte)'\\')
                {
                    if (_index < _data.Length)
                    {
                        _index++;
                    }

                    continue;
                }

                if (current == (byte)'(')
                {
                    depth++;
                }
                else if (current == (byte)')')
                {
                    depth--;
                }
            }

            return new PdfRaw(Slice(start, _index));
        }

        private PdfRaw ReadHex()
        {
            var start = _index;
            _index++;
            while (_index < _data.Length && _data[_index] != (byte)'>')
            {
                _index++;
            }

            if (_index >= _data.Length)
            {
                throw new InvalidOperationException("The PDF hex string ended early.");
            }

            _index++;
            return new PdfRaw(Slice(start, _index));
        }

        private bool Peek(byte value)
        {
            return _index + 1 < _data.Length && _data[_index] == value && _data[_index + 1] == value;
        }

        private bool StartsWith(string text)
        {
            if (_index + text.Length > _data.Length)
            {
                return false;
            }

            for (var i = 0; i < text.Length; i++)
            {
                if (_data[_index + i] != (byte)text[i])
                {
                    return false;
                }
            }

            return true;
        }

        private byte Next(int count)
        {
            var index = _index + count;
            return index < _data.Length ? _data[index] : (byte)0;
        }

        private string Slice(int start, int end)
        {
            return Encoding.Latin1.GetString(_data, start, end - start);
        }

        private static bool IsInteger(string raw)
        {
            var index = raw.Length > 0 && raw[0] is '+' or '-' ? 1 : 0;
            if (index == raw.Length)
            {
                return false;
            }

            for (; index < raw.Length; index++)
            {
                if (!char.IsAsciiDigit(raw[index]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsDigit(byte value)
        {
            return value is >= (byte)'0' and <= (byte)'9';
        }

        private static bool IsLetter(byte value)
        {
            return value is >= (byte)'A' and <= (byte)'Z' or >= (byte)'a' and <= (byte)'z';
        }

        private static bool IsHex(byte value)
        {
            return IsDigit(value)
                || value is >= (byte)'A' and <= (byte)'F'
                || value is >= (byte)'a' and <= (byte)'f';
        }

        private static bool IsSpace(byte value)
        {
            return value is 0 or 9 or 10 or 12 or 13 or 32;
        }

        private static bool IsDelimiter(byte value)
        {
            return value is (byte)'(' or (byte)')' or (byte)'<' or (byte)'>' or (byte)'[' or (byte)']'
                or (byte)'{' or (byte)'}' or (byte)'/' or (byte)'%';
        }

        private static bool IsNameByte(byte value)
        {
            return value != 0 && !IsSpace(value) && !IsDelimiter(value);
        }
    }
}
