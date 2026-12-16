using System.IO;
using System.Windows;
using Common.Core;

namespace Playground.App;

public partial class MainWindow : Window
{
    private readonly UIPersistence _persistence;

    public MainWindow(UIPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        InitializeComponent();
        _persistence = persistence;
        Viewer.PersistenceFault += OnPersistenceFault;
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        try
        {
            await Viewer.RestoreMarkupDefaultsAsync(_persistence);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            if (DataContext is MainWindowViewModel viewModel)
            {
                viewModel.Report(ex.Message);
            }
        }

        Viewer.Load(Path.Combine(AppContext.BaseDirectory, "sample.pdf"));
    }

    private void OnPersistenceFault(object? sender, PersistenceFault fault)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.Report(fault.Exception.Message);
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        Closed -= OnClosed;
        Viewer.PersistenceFault -= OnPersistenceFault;
        Viewer.Dispose();
    }
}
