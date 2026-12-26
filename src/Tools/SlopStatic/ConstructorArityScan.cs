using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SlopStatic;

internal static class ConstructorArityScan
{
    internal const string Section = "Constructor parameter counts";

    private const int Limit = 8;

    internal static IReadOnlyList<Hit> Evaluate(IReadOnlyList<ParsedUnit> units)
    {
        var hits = new List<Hit>();
        foreach (var unit in units)
        {
            if (!SurfaceScope.IsSurface(unit.File.Path) || !SurfaceScope.IsCSharp(unit.File.Path))
            {
                continue;
            }

            foreach (var type in unit.Root.DescendantNodes().OfType<TypeDeclarationSyntax>())
            {
                if (type.ParameterList is not null && type.ParameterList.Parameters.Count > Limit)
                {
                    hits.Add(HitFor(unit.File.Path, type.Identifier.ValueText, type.Identifier.ValueText, type.ParameterList.Parameters.Count));
                }

                foreach (var constructor in type.Members.OfType<ConstructorDeclarationSyntax>())
                {
                    var count = constructor.ParameterList.Parameters.Count;
                    if (count > Limit)
                    {
                        hits.Add(HitFor(unit.File.Path, type.Identifier.ValueText, constructor.Identifier.ValueText, count));
                    }
                }
            }
        }

        return hits;
    }

    private static Hit HitFor(string path, string typeName, string constructor, int count)
    {
        return new Hit(
            Section,
            path,
            typeName + "." + constructor,
            "Constructor takes " + count + " parameters.");
    }
}
