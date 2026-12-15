namespace Common.Core;

public static class UiJsonPath
{
    public static string Build(string appName)
    {
        ArgumentException.ThrowIfNullOrEmpty(appName);
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CSI Suite",
            appName,
            "ui.json");
    }
}
