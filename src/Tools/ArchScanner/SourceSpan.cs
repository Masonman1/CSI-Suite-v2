namespace ArchScanner;

internal readonly record struct SourceSpan(string Path, int StartLine, int EndLine);
