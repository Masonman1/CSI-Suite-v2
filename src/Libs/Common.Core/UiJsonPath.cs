namespace Common.Core;

public static class UiJsonPath
{
    public static string Folder(string appName)
    {
        ArgumentException.ThrowIfNullOrEmpty(appName);
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CSI Suite",
            appName);
    }

    public static string Build(string appName)
    {
        return Path.Combine(Folder(appName), "ui.json");
    }
}
