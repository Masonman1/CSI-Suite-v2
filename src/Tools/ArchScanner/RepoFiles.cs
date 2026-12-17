namespace ArchScanner;

internal static class RepoFiles
{
    internal static IReadOnlyList<string> SourceFiles(string root)
    {
        var files = new List<string>();
        if (!Directory.Exists(root))
        {
            return files;
        }

        foreach (var full in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var extension = Path.GetExtension(full);
            if (!extension.Equals(".cs", StringComparison.OrdinalIgnoreCase)
                && !extension.Equals(".xaml", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relative = Relative(root, full);
            if (IsExcluded(relative))
            {
                continue;
            }

            files.Add(relative);
        }

        files.Sort(StringComparer.Ordinal);
        return files;
    }

    internal static string Relative(string root, string full)
    {
        return Path.GetRelativePath(root, full).Replace('\\', '/');
    }

    internal static string Full(string root, string relative)
    {
        return Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
    }

    internal static bool IsLibrary(string relative)
    {
        return relative.StartsWith("src/Libs/", StringComparison.Ordinal) && !IsExcluded(relative);
    }

    internal static bool IsExcluded(string relative)
    {
        var segments = relative.Split('/');
        for (var index = 0; index < segments.Length - 1; index++)
        {
            var segment = segments[index];
            if (segment is "bin" or "obj" or ".git" or ".vs")
            {
                return true;
            }

            if (segment.EndsWith(".Tests", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
