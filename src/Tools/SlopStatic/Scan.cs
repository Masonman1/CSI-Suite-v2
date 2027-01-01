namespace SlopStatic;

internal static class SlopStaticScan
{
    internal static IReadOnlyList<Hit> Evaluate(IReadOnlyList<SourceFile> files)
    {
        var units = new List<ParsedUnit>();
        foreach (var file in files)
        {
            if (SurfaceScope.IsCSharp(file.Path) && !SurfaceScope.IsBuildOutput(file.Path))
            {
                units.Add(new ParsedUnit(file));
            }
        }

        var index = TypeIndex.Build(units);
        var hits = new List<Hit>();
        hits.AddRange(DuplicateFieldScan.Evaluate(units));
        hits.AddRange(SubscribeFanoutScan.Evaluate(units));
        hits.AddRange(ForwardFlagScan.Evaluate(units, index));
        hits.AddRange(EventFanoutScan.Evaluate(units, index));
        hits.AddRange(LiveToolSwitchScan.Evaluate(units, index));
        hits.AddRange(OrderCommentScan.Evaluate(files, units));
        hits.AddRange(ConstructorArityScan.Evaluate(units));
        hits.Sort(Hit.Compare);
        return hits;
    }
}
