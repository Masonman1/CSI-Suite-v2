using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Input;
using Common.Core;
using Common.UI;

namespace Playground.App;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private const string NoteKey = "Note";

    private readonly UIPersistence _persistence;
    private readonly RelayCommand _saveCommand;
    private readonly RelayCommand _loadCommand;
    private string _note = string.Empty;
    private string _status = string.Empty;
    private bool _busy;

    public MainWindowViewModel(UIPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
        _saveCommand = new RelayCommand(SaveAsync, () => !_busy);
        _loadCommand = new RelayCommand(LoadAsync, () => !_busy);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Note
    {
        get => _note;
        set => SetField(ref _note, value);
    }

    public string Status
    {
        get => _status;
        private set => SetField(ref _status, value);
    }

    public ICommand SaveCommand => _saveCommand;

    public ICommand LoadCommand => _loadCommand;

    private async Task SaveAsync()
    {
        if (_busy)
        {
            return;
        }

        SetBusy(true);
        try
        {
            await _persistence.SaveAsync(NoteKey, Note);
            Status = "Saved";
        }
        catch (IOException ex)
        {
            Status = ex.Message;
        }
        catch (UnauthorizedAccessException ex)
        {
            Status = ex.Message;
        }
        catch (JsonException ex)
        {
            Status = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task LoadAsync()
    {
        if (_busy)
        {
            return;
        }

        SetBusy(true);
        try
        {
            Note = await _persistence.LoadAsync(NoteKey);
            Status = "Loaded";
        }
        catch (IOException ex)
        {
            Status = ex.Message;
        }
        catch (UnauthorizedAccessException ex)
        {
            Status = ex.Message;
        }
        catch (JsonException ex)
        {
            Status = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _saveCommand.RaiseCanExecuteChanged();
        _loadCommand.RaiseCanExecuteChanged();
    }

    private void SetField(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        if (field == value)
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
