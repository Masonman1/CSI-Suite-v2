namespace SlopStatic;

internal static class SurfaceScope
{
    internal const string Prefix = "src/Libs/PdfViewer/Surface/";

    internal static bool IsSurface(string path)
    {
        return path.StartsWith(Prefix, StringComparison.Ordinal);
    }

    internal static bool IsCSharp(string path)
    {
        return path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);
    }

    internal static bool IsXaml(string path)
    {
        return path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase);
    }

    internal static bool IsTest(string path)
    {
        foreach (var segment in path.Split('/'))
        {
            if (segment.EndsWith(".Tests", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool IsBuildOutput(string path)
    {
        foreach (var segment in path.Split('/'))
        {
            if (segment is "bin" or "obj" or ".git" or ".vs")
            {
                return true;
            }
        }

        return false;
    }
}
