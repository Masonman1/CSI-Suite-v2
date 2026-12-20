using Common.Core;
using Xunit;

namespace Common.Core.Tests;

public sealed class UiJsonPathTests
{
    [Fact]
    public void Build_places_ui_json_under_the_app_folder()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CSI Suite");
        Assert.Equal(Path.Combine(root, "Playground"), UiJsonPath.Folder("Playground"));
        Assert.Equal(Path.Combine(root, "PdfViewer"), UiJsonPath.Folder("PdfViewer"));
        Assert.Equal(Path.Combine(root, "Playground", "ui.json"), UiJsonPath.Build("Playground"));
        Assert.Equal(Path.Combine(root, "PdfViewer", "ui.json"), UiJsonPath.Build("PdfViewer"));
    }

    [Fact]
    public void Build_rejects_null_or_empty_app_name()
    {
        Assert.Throws<ArgumentNullException>(() => UiJsonPath.Folder(null!));
        Assert.Throws<ArgumentException>(() => UiJsonPath.Folder(string.Empty));
        Assert.Throws<ArgumentNullException>(() => UiJsonPath.Build(null!));
        Assert.Throws<ArgumentException>(() => UiJsonPath.Build(string.Empty));
    }
}
