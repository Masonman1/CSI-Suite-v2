using System.Diagnostics.CodeAnalysis;

namespace ArchScanner;

internal static class Command
{
    internal const string Usage =
        """
        ArchScanner checks a diff or the current tree for copied helpers, dead code, duplicate owners, magic UI numbers, and library catches outside a host boundary.

        Tree mode:
          dotnet run --project src/Tools/ArchScanner -- --tree <repo-root>

        Diff mode (the working tree must be the new side of the diff):
          git diff --unified=0 <base> -- . | dotnet run --project src/Tools/ArchScanner -- --diff -

        Exit 0 when there are no findings. Exit 1 and print one finding per line when a rule fails. Exit 2 when the arguments or inputs are unusable.

        """;

    [SuppressMessage("NDepend", "ND1003:AvoidMethodsTooBigTooComplex", Justification = "single-concern ArchScanner command entry.")]
    internal static int Execute(string[] args, TextWriter output, TextReader input)
    {
        string? mode = null;
        string? root = null;
        string? diffPath = null;
        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index];
            if (arg is "--help" or "-h")
            {
                output.Write(Usage);
                return 0;
            }

            if (arg == "--tree")
            {
                mode = "tree";
                if (index + 1 < args.Length && !args[index + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    root = args[++index];
                }

                continue;
            }

            if (arg == "--diff")
            {
                mode = "diff";
                if (index + 1 >= args.Length)
                {
                    output.Write(Usage);
                    return 2;
                }

                diffPath = args[++index];
                continue;
            }

            if (arg == "--root")
            {
                if (index + 1 >= args.Length)
                {
                    output.Write(Usage);
                    return 2;
                }

                root = args[++index];
                continue;
            }

            output.Write(Usage);
            return 2;
        }

        if (mode is null)
        {
            output.Write(Usage);
            return 2;
        }

        root ??= Directory.GetCurrentDirectory();
        if (!Directory.Exists(root))
        {
            output.WriteLine("root not found: " + root);
            return 2;
        }

        IReadOnlyList<Finding> findings;
        if (mode == "tree")
        {
            findings = Scan.Tree(root);
        }
        else
        {
            if (diffPath == "-")
            {
                findings = Scan.Diff(root, input.ReadToEnd());
            }
            else if (diffPath is null || !File.Exists(diffPath))
            {
                output.WriteLine("diff not found: " + diffPath);
                return 2;
            }
            else
            {
                findings = Scan.Diff(root, File.ReadAllText(diffPath));
            }
        }

        foreach (var finding in findings)
        {
            output.WriteLine(finding.Text);
        }

        return findings.Count == 0 ? 0 : 1;
    }
}
