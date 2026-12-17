using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchScanner;

internal static class SyntaxFacts
{
    internal static int StartLine(SyntaxNode node)
    {
        return node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
    }

    internal static int EndLine(SyntaxNode node)
    {
        return node.GetLocation().GetLineSpan().EndLinePosition.Line + 1;
    }

    internal static SourceSpan Span(string path, SyntaxNode node)
    {
        return new SourceSpan(path, StartLine(node), EndLine(node));
    }

    internal static bool HasPublic(SyntaxTokenList modifiers)
    {
        return modifiers.Any(SyntaxKind.PublicKeyword);
    }

    internal static string Tokens(SyntaxNode node)
    {
        var builder = new StringBuilder();
        foreach (var token in node.DescendantTokens())
        {
            if (builder.Length > 0)
            {
                builder.Append(' ');
            }

            builder.Append(token.Text);
        }

        return builder.ToString();
    }

    internal static int TokenCount(SyntaxNode node)
    {
        var count = 0;
        foreach (var token in node.DescendantTokens())
        {
            count++;
        }

        return count;
    }

    internal static string NameText(SyntaxNode node)
    {
        var builder = new StringBuilder();
        foreach (var token in node.DescendantTokens())
        {
            builder.Append(token.Text);
        }

        return builder.ToString();
    }

    internal static string Namespace(SyntaxNode node)
    {
        var space = node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault();
        if (space is null)
        {
            return "";
        }

        return NameText(space.Name);
    }

    internal static string TypeChain(SyntaxNode node)
    {
        var names = new List<string>();
        for (var current = node; current is not null; current = current.Parent)
        {
            if (current is BaseTypeDeclarationSyntax type)
            {
                names.Add(type.Identifier.ValueText);
            }
        }

        names.Reverse();
        return string.Join(".", names);
    }

    internal static string QualifiedType(SyntaxNode node)
    {
        var chain = TypeChain(node);
        var space = Namespace(node);
        if (space.Length == 0)
        {
            return chain;
        }

        if (chain.Length == 0)
        {
            return space;
        }

        return space + "." + chain;
    }
}
