using System.Windows;
using Common.Core;
using Common.UI;

namespace Playground.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.Apply(Resources);
        var persistence = new UIPersistence(UiJsonPath.Build("Playground"));
        var viewModel = new MainWindowViewModel(persistence);
        new MainWindow(persistence) { DataContext = viewModel }.Show();
    }
}
