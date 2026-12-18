using System.Windows.Controls;
using Playground.App;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class SurfaceHostTests
{
    [Fact]
    public void Surface_host_constructs()
    {
        ViewerTestHost.Run(() =>
        {
            var window = new SurfaceHostWindow();
            try
            {
                Assert.Equal("Surface", window.Title);
                Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                Assert.Equal("Rectangle", Assert.IsType<Button>(window.FindName("RectangleButton")).Content);
                Assert.Equal("Line", Assert.IsType<Button>(window.FindName("LineButton")).Content);
            }
            finally
            {
                window.Close();
            }
        });
    }
}
