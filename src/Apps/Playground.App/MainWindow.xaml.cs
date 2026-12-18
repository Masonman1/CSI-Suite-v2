using System.Windows;
using Common.Core;
using Common.UI;

namespace Playground.App;

public partial class MainWindow : Window
{
    private readonly UIPersistence _persistence;
    private readonly WindowPlacement _placement;
    private SurfaceHostWindow? _surfaceHost;
    private Task _placementSaved = Task.CompletedTask;

    internal Task PlacementSaved => _placementSaved;

    public MainWindow(UIPersistence persistence, WindowPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(placement);
        InitializeComponent();
        _persistence = persistence;
        _placement = placement;
        WindowBounds.Apply(this, placement);
        Viewer.PersistenceFault += OnPersistenceFault;
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        var viewModel = DataContext as MainWindowViewModel;
        try
        {
            await Viewer.RestoreMarkupDefaultsAsync(_persistence);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            if (viewModel is not null)
            {
                viewModel.Report(ex.Message);
            }
        }

        if (viewModel is not null)
        {
            viewModel.LoadSample(Viewer.Load);
        }
    }

    private void OnSurface(object sender, RoutedEventArgs e)
    {
        if (_surfaceHost is null)
        {
            _surfaceHost = new SurfaceHostWindow(_persistence);
            _surfaceHost.Closed += OnSurfaceClosed;
        }

        if (_surfaceHost.WindowState == WindowState.Minimized)
        {
            _surfaceHost.WindowState = WindowState.Normal;
        }

        _surfaceHost.Show();
        _surfaceHost.Activate();
    }

    private void OnSurfaceClosed(object? sender, EventArgs e)
    {
        if (_surfaceHost is null)
        {
            return;
        }

        _surfaceHost.Closed -= OnSurfaceClosed;
        _surfaceHost = null;
    }

    private void OnPersistenceFault(object? sender, PersistenceFault fault)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.Report(fault.Exception.Message);
        }
    }

    private async void OnClosed(object? sender, EventArgs e)
    {
        Closed -= OnClosed;
        Viewer.PersistenceFault -= OnPersistenceFault;
        var bounds = WindowBounds.Read(this);
        Viewer.Dispose();
        _placementSaved = WindowPlacementSave.SaveAsync(_persistence, _placement, bounds, ReportPlacement);
        await _placementSaved;
    }

    private void ReportPlacement(string message)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.Report(message);
        }
    }
}
