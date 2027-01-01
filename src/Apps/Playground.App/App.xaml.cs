using System.Windows;
using Common.Core;
using Common.UI;
using PdfViewer;
using PdfViewer.Surface;
using System.Diagnostics.CodeAnalysis;

namespace Playground.App;

[SuppressMessage("NDepend", "ND2014:AvoidNamingTypesAndNamespacesWithTheSameIdentifier", Justification = "WPF Application class named App in namespace Playground.App.")]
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
        var persistence = new UIPersistence(UiJsonPath.Build("Playground"));
        string? placementError = null;
        var placement = await WindowPlacementLoad.LoadAsync(persistence, message => placementError = message);
        var stamps = new StampLibrary(StampLibraryPath.Build("Playground"));
        var window = new SurfaceHostWindow(persistence, placement, stamps);
        window.Show();
        await window.LoadSampleAsync();
        if (placementError is not null)
        {
            window.Report(placementError);
        }
    }
}
