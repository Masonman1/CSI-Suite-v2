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
        var placement = new WindowPlacement();
        string? placementError = null;
        try
        {
            await placement.LoadAsync(persistence);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            placementError = ex.Message;
        }

        var window = new MainWindow(persistence, placement);
        if (placementError is not null)
        {
            window.Report(placementError);
        }

        await window.RestoreMarkupDefaultsAsync();
        window.Show();
    }
}
