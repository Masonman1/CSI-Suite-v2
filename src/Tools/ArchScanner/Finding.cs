namespace ArchScanner;

internal readonly record struct SourceSpan(string Path, int StartLine, int EndLine);

internal sealed class Finding
{
    internal Finding(string rule, string message, IReadOnlyList<SourceSpan> spans)
    {
        Rule = rule;
        Message = message;
        Spans = Order(spans);
    }

    internal string Rule { get; }

    internal string Message { get; }

    internal IReadOnlyList<SourceSpan> Spans { get; }

    internal string Path => Spans[0].Path;

    internal int Line => Spans[0].StartLine;

    internal string Text => $"{Rule} {Path}:{Line} {Message}";

    internal static int Compare(Finding left, Finding right)
    {
        var rule = string.CompareOrdinal(left.Rule, right.Rule);
        if (rule != 0)
        {
            return rule;
        }

        var path = string.CompareOrdinal(left.Path, right.Path);
        if (path != 0)
        {
            return path;
        }

        var line = left.Line.CompareTo(right.Line);
        if (line != 0)
        {
            return line;
        }

        return string.CompareOrdinal(left.Message, right.Message);
    }

    private static IReadOnlyList<SourceSpan> Order(IReadOnlyList<SourceSpan> spans)
    {
        var ordered = new List<SourceSpan>(spans);
        ordered.Sort(static (left, right) =>
        {
            var path = string.CompareOrdinal(left.Path, right.Path);
            if (path != 0)
            {
                return path;
            }

            var line = left.StartLine.CompareTo(right.StartLine);
            if (line != 0)
            {
                return line;
            }

            return left.EndLine.CompareTo(right.EndLine);
        });
        return ordered;
    }
}
