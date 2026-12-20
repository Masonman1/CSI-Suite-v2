namespace Common.Core;

public static class StampLibraryPath
{
    public static string In(string folder)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        return Path.Combine(folder, "stamps");
    }

    public static string Build(string appName)
    {
        return In(UiJsonPath.Folder(appName));
    }
}
