using System.IO;
using System.Text.Json;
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
        catch (IOException ex)
        {
            placementError = ex.Message;
        }
        catch (UnauthorizedAccessException ex)
        {
            placementError = ex.Message;
        }
        catch (JsonException ex)
        {
            placementError = ex.Message;
        }

        var window = new MainWindow(persistence, placement);
        if (placementError is not null)
        {
            window.Report(placementError);
        }

        window.Show();
    }
}
