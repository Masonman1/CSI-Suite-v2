using System.Diagnostics.CodeAnalysis;

namespace ArchScanner;

internal sealed class DiffMap
{
    private readonly Dictionary<string, List<int>> _added = new(StringComparer.Ordinal);

    internal bool Overlaps(string path, int start, int end)
    {
        if (!_added.TryGetValue(path, out var lines))
        {
            return false;
        }

        foreach (var line in lines)
        {
            if (line >= start && line <= end)
            {
                return true;
            }
        }

        return false;
    }

    [SuppressMessage("NDepend", "ND1003:AvoidMethodsTooBigTooComplex", Justification = "single-concern unified-diff parser.")]
    internal static DiffMap Parse(string text)
    {
        var map = new DiffMap();
        string? path = null;
        var newLine = 0;
        var inHunk = false;
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        foreach (var line in normalized.Split('\n'))
        {
            if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                path = null;
                inHunk = false;
                continue;
            }

            if (line.StartsWith("+++ ", StringComparison.Ordinal))
            {
                path = PathFrom(line[4..]);
                inHunk = false;
                continue;
            }

            if (line.StartsWith("@@ ", StringComparison.Ordinal) || line.StartsWith("@@", StringComparison.Ordinal))
            {
                inHunk = TryHunk(line, out newLine);
                continue;
            }

            if (!inHunk || path is null || line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith('\\'))
            {
                continue;
            }

            if (line.StartsWith('+'))
            {
                map.Add(path, newLine);
                newLine++;
                continue;
            }

            if (line.StartsWith('-'))
            {
                continue;
            }

            newLine++;
        }

        return map;
    }

    private void Add(string path, int line)
    {
        if (!_added.TryGetValue(path, out var lines))
        {
            lines = new List<int>();
            _added.Add(path, lines);
        }

        lines.Add(line);
    }

    private static string? PathFrom(string raw)
    {
        var text = raw.Trim();
        if (text.Length >= 2 && text[0] == '"')
        {
            text = text.Trim('"');
        }

        if (text.StartsWith("b/", StringComparison.Ordinal) || text.StartsWith("a/", StringComparison.Ordinal))
        {
            text = text[2..];
        }

        if (text is "/dev/null" or "dev/null")
        {
            return null;
        }

        return text.Replace('\\', '/');
    }

    private static bool TryHunk(string line, out int newLine)
    {
        newLine = 0;
        var plus = line.IndexOf('+');
        if (plus < 0 || plus + 1 >= line.Length)
        {
            return false;
        }

        var end = plus + 1;
        while (end < line.Length && line[end] != ' ' && line[end] != '@')
        {
            end++;
        }

        var spec = line[(plus + 1)..end];
        var comma = spec.IndexOf(',');
        var number = comma < 0 ? spec : spec[..comma];
        return int.TryParse(number, out newLine);
    }
}
