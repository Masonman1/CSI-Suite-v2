using Common.Core;
using Xunit;

namespace Common.Core.Tests;

public sealed class StampLibraryPathTests
{
    [Fact]
    public void Build_places_stamps_under_the_app_folder()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CSI Suite");
        Assert.Equal(Path.Combine(root, "Playground", "stamps"), StampLibraryPath.Build("Playground"));
        Assert.Equal(Path.Combine(root, "PdfViewer", "stamps"), StampLibraryPath.Build("PdfViewer"));
        Assert.Equal(Path.Combine("data", "stamps"), StampLibraryPath.In("data"));
    }

    [Fact]
    public void Build_rejects_null_or_empty_names()
    {
        Assert.Throws<ArgumentNullException>(() => StampLibraryPath.Build(null!));
        Assert.Throws<ArgumentException>(() => StampLibraryPath.Build(string.Empty));
        Assert.Throws<ArgumentNullException>(() => StampLibraryPath.In(null!));
        Assert.Throws<ArgumentException>(() => StampLibraryPath.In(string.Empty));
    }
}
