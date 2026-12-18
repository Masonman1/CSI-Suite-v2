using System.Windows;
using Common.Core;
using Common.UI;

namespace Playground.App;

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
        var viewModel = new MainWindowViewModel(persistence);
        var placement = await WindowPlacementLoad.LoadAsync(persistence, viewModel.Report);
        var window = new MainWindow(persistence, placement) { DataContext = viewModel };

        window.Show();
    }
}
