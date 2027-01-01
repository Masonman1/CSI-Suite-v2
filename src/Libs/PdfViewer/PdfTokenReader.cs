using System.Globalization;
using System.Text;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal abstract class PdfValue;

internal sealed class PdfName : PdfValue
{
    public PdfName(string text)
    {
        Text = text;
    }

    public string Text { get; }
}

internal sealed class PdfNumber : PdfValue
{
    public PdfNumber(string raw)
    {
        Raw = raw;
    }

    public string Raw { get; }
}

internal sealed class PdfWord : PdfValue
{
    public PdfWord(string text)
    {
        Text = text;
    }

    public string Text { get; }
}

internal sealed class PdfRaw : PdfValue
{
    public PdfRaw(string text)
    {
        Text = text;
    }

    public string Text { get; }
}

internal sealed class PdfRef : PdfValue
{
    public PdfRef(int number, int generation)
    {
        Number = number;
        Generation = generation;
    }

    public int Number { get; }

    public int Generation { get; }
}

internal sealed class PdfArray : PdfValue
{
    public List<PdfValue> Items { get; } = new();
}

internal sealed class PdfDict : PdfValue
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

[SuppressMessage("NDepend", "ND1000:AvoidTypesTooBig", Justification = "single-concern PDF token reader owner.")]
internal sealed class PdfTokenReader
{
    private readonly byte[] _data;
    private int _index;

    public PdfTokenReader(byte[] data, int index)
    {
        _data = data;
        _index = index;
    }

    public static string Write(PdfValue value)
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

    public static string WriteName(string text)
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

        ReadExponent();
        return Slice(start, _index);
    }

    private void ReadExponent()
    {
        if (_index >= _data.Length || _data[_index] is not ((byte)'e' or (byte)'E'))
        {
            return;
        }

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
