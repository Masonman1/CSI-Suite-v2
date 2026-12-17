namespace ArchScanner.Tests;

internal static class Fixture
{
    internal static string Create(params (string Path, string Content)[] files)
    {
        var root = Path.Combine(Path.GetTempPath(), "archscan-" + Guid.NewGuid().ToString("N"));
        foreach (var file in files)
        {
            var full = Path.Combine(root, file.Path.Replace('/', Path.DirectorySeparatorChar));
            var directory = Path.GetDirectoryName(full);
            if (directory is not null)
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(full, file.Content);
        }

        return root;
    }

    internal static void Delete(string root)
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    internal static string AddedFile(string path, string content)
    {
        var normalized = content.Replace("\r\n", "\n", StringComparison.Ordinal);
        if (normalized.EndsWith('\n'))
        {
            normalized = normalized[..^1];
        }

        var lines = normalized.Split('\n');
        var builder = new System.Text.StringBuilder();
        builder.Append("diff --git a/").Append(path).Append(" b/").Append(path).Append('\n');
        builder.Append("--- /dev/null\n");
        builder.Append("+++ b/").Append(path).Append('\n');
        builder.Append("@@ -0,0 +1,").Append(lines.Length.ToString()).Append(" @@\n");
        foreach (var line in lines)
        {
            builder.Append('+').Append(line).Append('\n');
        }

        return builder.ToString();
    }
}
