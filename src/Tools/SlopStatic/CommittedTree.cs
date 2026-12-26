using System.Diagnostics;
using System.Text;

namespace SlopStatic;

internal static class CommittedTree
{
    internal static string Head(string root)
    {
        return Git(root, "rev-parse", "HEAD").Trim();
    }

    internal static IReadOnlyList<SourceFile> Load(string root)
    {
        var listing = Git(root, "ls-tree", "-r", "--name-only", "HEAD");
        var files = new List<SourceFile>();
        foreach (var raw in listing.Split('\n'))
        {
            var path = raw.Trim().Replace('\\', '/');
            if (path.Length == 0 || SurfaceScope.IsBuildOutput(path))
            {
                continue;
            }

            if (!SurfaceScope.IsCSharp(path) && !SurfaceScope.IsXaml(path))
            {
                continue;
            }

            files.Add(new SourceFile(path, Git(root, "show", "HEAD:" + path)));
        }

        files.Sort(static (left, right) => string.CompareOrdinal(left.Path, right.Path));
        return files;
    }

    private static string Git(string root, params string[] args)
    {
        var start = new ProcessStartInfo
        {
            FileName = "git",
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        using var process = Process.Start(start);
        if (process is null)
        {
            throw new InvalidOperationException("git did not start.");
        }

        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(error.Length == 0 ? "git failed." : error.Trim());
        }

        return output;
    }
}
