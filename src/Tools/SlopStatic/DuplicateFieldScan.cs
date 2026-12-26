using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SlopStatic;

internal static class DuplicateFieldScan
{
    internal const string Section = "Duplicate field names";

    internal static IReadOnlyList<Hit> Evaluate(IReadOnlyList<ParsedUnit> units)
    {
        var sites = new Dictionary<string, List<FieldSite>>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            if (!SurfaceScope.IsSurface(unit.File.Path) || !SurfaceScope.IsCSharp(unit.File.Path))
            {
                continue;
            }

            foreach (var type in unit.Root.DescendantNodes().OfType<TypeDeclarationSyntax>())
            {
                foreach (var field in type.Members.OfType<FieldDeclarationSyntax>())
                {
                    foreach (var variable in field.Declaration.Variables)
                    {
                        var name = variable.Identifier.ValueText;
                        if (!sites.TryGetValue(name, out var list))
                        {
                            list = [];
                            sites.Add(name, list);
                        }

                        list.Add(new FieldSite(unit.File.Path, type.Identifier.ValueText, name));
                    }
                }
            }
        }

        var hits = new List<Hit>();
        foreach (var pair in sites)
        {
            var types = pair.Value
                .Select(static site => site.TypeName)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(static name => name, StringComparer.Ordinal)
                .ToList();
            if (types.Count < 2)
            {
                continue;
            }

            foreach (var site in pair.Value)
            {
                hits.Add(new Hit(
                    Section,
                    site.Path,
                    site.TypeName + "." + site.FieldName,
                    "Field name appears on " + types.Count + " types: " + string.Join(", ", types) + "."));
            }
        }

        return hits;
    }

    private readonly record struct FieldSite(string Path, string TypeName, string FieldName);
}
