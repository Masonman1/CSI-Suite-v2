using System.IO;
using System.Windows;
using Common.Core;
using Common.UI;

namespace Playground.App;

public partial class App : Application
{
    private static string StorePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CSI Suite",
            "Playground",
            "ui.json");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.Apply(Resources);
        var persistence = new UIPersistence(StorePath);
        var viewModel = new MainWindowViewModel(persistence);
        new MainWindow { DataContext = viewModel }.Show();
    }
}
