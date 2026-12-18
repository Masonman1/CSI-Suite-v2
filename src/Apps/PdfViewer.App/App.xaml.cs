using System.Windows;
using Common.Core;
using Common.UI;
using PdfViewer;

namespace PdfViewer.App;

public partial class App : Application
{
    public App()
    {
        Startup += OnStarted;
    }

    private async void OnStarted(object sender, StartupEventArgs e)
    {
        Startup -= OnStarted;
        ThemeManager.Apply(Resources);
        var persistence = new UIPersistence(UiJsonPath.Build("PdfViewer"));
        string? placementError = null;
        var placement = await WindowPlacementLoad.LoadAsync(persistence, message => placementError = message);
        var window = CreateMainWindow(persistence, placement);
        if (placementError is not null)
        {
            window.ReportAfterTools(placementError);
        }

        window.Show();
    }

    internal static SurfaceHostWindow CreateMainWindow(UIPersistence persistence, WindowPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(placement);
        return new SurfaceHostWindow(persistence, placement)
        {
            Title = "PDF Viewer"
        };
    }
}
