using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SlopStatic;

internal sealed class ParsedUnit
{
    internal ParsedUnit(SourceFile file)
    {
        File = file;
        Tree = (CSharpSyntaxTree)CSharpSyntaxTree.ParseText(file.Text, path: file.Path);
        Root = (CompilationUnitSyntax)Tree.GetRoot();
    }

    internal SourceFile File { get; }

    internal CSharpSyntaxTree Tree { get; }

    internal CompilationUnitSyntax Root { get; }
}
