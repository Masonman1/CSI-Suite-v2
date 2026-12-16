using System.IO;
using System.Windows;
using Common.Core;
using Common.UI;

namespace Playground.App;

public partial class MainWindow : Window
{
    private readonly UIPersistence _persistence;
    private readonly WindowPlacement _placement;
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

    private async void OnClosed(object? sender, EventArgs e)
    {
        Closed -= OnClosed;
        Viewer.PersistenceFault -= OnPersistenceFault;
        var bounds = WindowBounds.Read(this);
        Viewer.Dispose();
        var done = new TaskCompletionSource();
        _placementSaved = done.Task;
        try
        {
            await _placement.LoadAsync(_persistence);
            var finite = WindowBounds.Finite(bounds.Left, bounds.Top, bounds.Width, bounds.Height, _placement);
            await _placement.SaveAsync(_persistence, finite.Left, finite.Top, finite.Width, finite.Height, bounds.State);
            done.TrySetResult();
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            if (DataContext is MainWindowViewModel viewModel)
            {
                viewModel.Report(ex.Message);
            }

            done.TrySetResult();
        }
        catch (Exception ex)
        {
            done.TrySetException(ex);
            throw;
        }
    }
}
