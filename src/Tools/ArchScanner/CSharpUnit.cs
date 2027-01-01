using Microsoft.CodeAnalysis;

namespace ArchScanner;

internal sealed class CSharpUnit
{
    internal CSharpUnit(string path, SyntaxTree tree)
    {
        Path = path;
        Tree = tree;
    }

    internal string Path { get; }

    internal SyntaxTree Tree { get; }
}
