using System.Windows;
using Common.Core;
using Common.UI;

namespace PdfViewer.App;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.Apply(Resources);
        var persistence = new UIPersistence(UiJsonPath.Build("PdfViewer"));
        string? placementError = null;
        var placement = await WindowPlacementLoad.LoadAsync(persistence, message => placementError = message);

        var window = new MainWindow(persistence, placement);
        if (placementError is not null)
        {
            window.Report(placementError);
        }

        await window.RestoreMarkupDefaultsAsync();
        window.Show();
    }
}
