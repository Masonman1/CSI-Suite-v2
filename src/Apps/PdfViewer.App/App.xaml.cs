using System.IO;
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
        var persistencePath = UiJsonPath.Build("PdfViewer");
        var persistence = new UIPersistence(persistencePath);
        var stampRoot = Path.GetDirectoryName(persistencePath) ?? throw new InvalidOperationException("Stamp library folder is missing.");
        var stamps = new StampLibrary(Path.Combine(stampRoot, "stamps"));
        string? placementError = null;
        var placement = await WindowPlacementLoad.LoadAsync(persistence, message => placementError = message);

        var window = new MainWindow(persistence, placement);
        window.DataContext = new MainWindowViewModel(window, stamps);
        if (placementError is not null)
        {
            window.Report(placementError);
        }

        await window.RestoreMarkupDefaultsAsync();
        window.Show();
    }
}
