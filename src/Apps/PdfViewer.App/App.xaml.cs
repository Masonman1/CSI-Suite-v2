using System.Windows;
using Common.Core;
using Common.UI;
using PdfViewer;
using PdfViewer.Surface;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer.App;

[SuppressMessage("NDepend", "ND2014:AvoidNamingTypesAndNamespacesWithTheSameIdentifier", Justification = "WPF Application class named App in namespace PdfViewer.App.")]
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
        var stamps = new StampLibrary(StampLibraryPath.Build("PdfViewer"));
        var window = CreateMainWindow(persistence, placement, stamps);
        if (placementError is not null)
        {
            window.ReportAfterTools(placementError);
        }

        window.Show();
    }

    internal static SurfaceHostWindow CreateMainWindow(UIPersistence persistence, WindowPlacement placement, StampLibrary stamps)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(placement);
        ArgumentNullException.ThrowIfNull(stamps);
        return new SurfaceHostWindow(persistence, placement, stamps)
        {
            Title = "PDF Viewer"
        };
    }
}
