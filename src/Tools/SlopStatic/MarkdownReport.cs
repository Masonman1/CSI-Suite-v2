using System.Text;

namespace SlopStatic;

internal static class MarkdownReport
{
    private static readonly string[] Sections =
    [
        DuplicateFieldScan.Section,
        SubscribeFanoutScan.Section,
        ForwardFlagScan.Section,
        EventFanoutScan.Section,
        LiveToolSwitchScan.Section,
        OrderCommentScan.Section,
        ConstructorArityScan.Section
    ];

    internal static string Write(string head, IReadOnlyList<Hit> hits)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Static slop scan");
        builder.AppendLine();
        builder.AppendLine("Committed tree: `" + head + "`");
        builder.AppendLine("Focus: `src/Libs/PdfViewer/Surface/`");
        builder.AppendLine("Hits: " + hits.Count);
        builder.AppendLine();

        foreach (var section in Sections)
        {
            builder.AppendLine("## " + section);
            builder.AppendLine();
            var sectionHits = hits.Where(hit => hit.Section == section).ToList();
            if (sectionHits.Count == 0)
            {
                builder.AppendLine("None.");
                builder.AppendLine();
                continue;
            }

            foreach (var hit in sectionHits)
            {
                builder.AppendLine("- `" + hit.Path + "` — `" + hit.Member + "` — " + hit.Note);
            }

            builder.AppendLine();
        }

        return builder.ToString();
    }
}
