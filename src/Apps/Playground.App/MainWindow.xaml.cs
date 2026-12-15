using System.IO;
using System.Windows;

namespace Playground.App;

public partial class MainWindow : Window
{
    public static readonly double InitialWidth = 960;
    public static readonly double InitialHeight = 720;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        pdfViewer.Load(Path.Combine(AppContext.BaseDirectory, "sample.pdf"));
    }
}
