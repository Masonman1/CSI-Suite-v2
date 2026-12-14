using System.IO;
using System.Windows;

namespace Playground.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        Viewer.Load(Path.Combine(AppContext.BaseDirectory, "sample.pdf"));
    }
}
