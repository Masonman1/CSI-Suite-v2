using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchScanner;

internal static class OneOwnerRule
{
    internal static IReadOnlyList<Finding> Evaluate(IReadOnlyList<CSharpUnit> units)
    {
        var findings = new List<Finding>();
        findings.AddRange(DuplicateTypes(units));
        findings.AddRange(DuplicateMethods(units));
        return findings;
    }

    private static IReadOnlyList<Finding> DuplicateTypes(IReadOnlyList<CSharpUnit> units)
    {
        var groups = new Dictionary<string, List<TypeSite>>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            foreach (var member in unit.Tree.GetRoot().DescendantNodes().OfType<MemberDeclarationSyntax>())
            {
                if (!IsPublicType(member))
                {
                    continue;
                }

                var name = QualifiedName(member);
                if (name.Length == 0)
                {
                    continue;
                }

                Add(groups, name, new TypeSite(unit.Path, member, member.Modifiers.Any(SyntaxKind.PartialKeyword)));
            }
        }

        var findings = new List<Finding>();
        foreach (var pair in groups)
        {
            var sites = pair.Value;
            if (sites.Count < 2 || AllPartial(sites))
            {
                continue;
            }

            findings.Add(Describe("public type " + pair.Key, sites));
        }

        return findings;
    }

    private static IReadOnlyList<Finding> DuplicateMethods(IReadOnlyList<CSharpUnit> units)
    {
        var groups = new Dictionary<string, List<TypeSite>>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            foreach (var method in unit.Tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
            {
                if (!IsKeyMethod(method))
                {
                    continue;
                }

                var signature = SyntaxFacts.QualifiedType(method) + "." + Signature(method);
                var key = signature;
                Add(groups, key, new TypeSite(unit.Path, method, partial: false));
            }
        }

        var findings = new List<Finding>();
        foreach (var pair in groups)
        {
            if (pair.Value.Count < 2)
            {
                continue;
            }

            findings.Add(Describe("public method " + pair.Key, pair.Value));
        }

        return findings;
    }

    private static Finding Describe(string title, List<TypeSite> sites)
    {
        sites.Sort(static (left, right) =>
        {
            var path = string.CompareOrdinal(left.Path, right.Path);
            if (path != 0)
            {
                return path;
            }

            return SyntaxFacts.StartLine(left.Member).CompareTo(SyntaxFacts.StartLine(right.Member));
        });
        var places = new List<string>(sites.Count);
        var spans = new List<SourceSpan>(sites.Count);
        foreach (var site in sites)
        {
            var line = SyntaxFacts.StartLine(site.Member);
            places.Add(site.Path + ":" + line);
            spans.Add(SyntaxFacts.Span(site.Path, site.Member));
        }

        return new Finding("one-owner", title + " is defined in " + string.Join(" and ", places), spans);
    }

    private static bool AllPartial(List<TypeSite> sites)
    {
        foreach (var site in sites)
        {
            if (!site.Partial)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsPublicType(MemberDeclarationSyntax member)
    {
        if (member is not (
            ClassDeclarationSyntax
            or StructDeclarationSyntax
            or RecordDeclarationSyntax
            or InterfaceDeclarationSyntax
            or EnumDeclarationSyntax
            or DelegateDeclarationSyntax))
        {
            return false;
        }

        return SyntaxFacts.HasPublic(member.Modifiers);
    }

    private static bool IsKeyMethod(MethodDeclarationSyntax method)
    {
        return SyntaxFacts.HasPublic(method.Modifiers)
            && method.Modifiers.Any(SyntaxKind.StaticKeyword)
            && method.ExplicitInterfaceSpecifier is null
            && !method.Modifiers.Any(SyntaxKind.OverrideKeyword);
    }

    private static string QualifiedName(MemberDeclarationSyntax member)
    {
        if (member is DelegateDeclarationSyntax deleg)
        {
            var space = SyntaxFacts.Namespace(deleg);
            var chain = SyntaxFacts.TypeChain(deleg);
            var name = chain.Length == 0 ? deleg.Identifier.ValueText : chain + "." + deleg.Identifier.ValueText;
            return space.Length == 0 ? name : space + "." + name;
        }

        return SyntaxFacts.QualifiedType(member);
    }

    private static string Signature(MethodDeclarationSyntax method)
    {
        var types = new List<string>();
        foreach (var parameter in method.ParameterList.Parameters)
        {
            var modifier = parameter.Modifiers.Count == 0 ? "" : parameter.Modifiers.ToString() + " ";
            var type = parameter.Type is null ? "" : SyntaxFacts.NameText(parameter.Type);
            types.Add(modifier + type);
        }

        var arity = method.TypeParameterList?.Parameters.Count ?? 0;
        var name = method.Identifier.ValueText;
        if (arity > 0)
        {
            name = name + "`" + arity.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return name + "(" + string.Join(", ", types) + ")";
    }

    private static void Add(Dictionary<string, List<TypeSite>> groups, string key, TypeSite site)
    {
        if (!groups.TryGetValue(key, out var sites))
        {
            sites = new List<TypeSite>();
            groups.Add(key, sites);
        }

        sites.Add(site);
    }

    private sealed class TypeSite
    {
        internal TypeSite(string path, MemberDeclarationSyntax member, bool partial)
        {
            Path = path;
            Member = member;
            Partial = partial;
        }

        internal string Path { get; }

        internal MemberDeclarationSyntax Member { get; }

        internal bool Partial { get; }
    }
}
