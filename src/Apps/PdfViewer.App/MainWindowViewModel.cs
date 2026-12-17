using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using Common.UI;
using PdfViewer;

namespace PdfViewer.App;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly IPdfHostShell _shell;
    private readonly StampLibrary _stamps;
    private readonly RelayCommand _openCommand;
    private readonly RelayCommand _saveCommand;
    private readonly RelayCommand _splitCommand;
    private readonly RelayCommand _extractCommand;
    private readonly RelayCommand _cropCommand;
    private readonly RelayCommand _bookmarkCommand;
    private readonly RelayCommand _lineCommand;
    private readonly RelayCommand _arrowCommand;
    private readonly RelayCommand _rectangleCommand;
    private readonly RelayCommand _highlightCommand;
    private readonly RelayCommand _typewriterCommand;
    private readonly RelayCommand _textBoxCommand;
    private readonly RelayCommand _calloutCommand;
    private readonly RelayCommand _cloudCommand;
    private readonly RelayCommand _approvedStampCommand;
    private readonly RelayCommand _draftStampCommand;
    private readonly RelayCommand _confidentialStampCommand;
    private readonly RelayCommand _finalStampCommand;
    private readonly RelayCommand _imageStampCommand;
    private readonly RelayCommand _addStampCommand;
    private readonly List<RelayCommand> _placeCommands = new();
    private readonly RelayCommand[] _documentCommands;
    private string? _path;
    private string _status = string.Empty;
    private bool _hasDocument;
    private bool _busy;

    public MainWindowViewModel(IPdfHostShell shell, StampLibrary stamps)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(stamps);
        _shell = shell;
        _stamps = stamps;
        _openCommand = new RelayCommand(OpenAsync, () => !_busy);
        _saveCommand = new RelayCommand(SaveAsync, DocumentReady);
        _splitCommand = new RelayCommand(SplitAsync, DocumentReady);
        _extractCommand = new RelayCommand(ExtractAsync, DocumentReady);
        _cropCommand = Tool(() =>
        {
            _shell.BeginCrop();
            return Task.CompletedTask;
        });
        _bookmarkCommand = Tool(() =>
        {
            _shell.AddBookmark();
            return Task.CompletedTask;
        });
        _lineCommand = Tool(_shell.BeginLine);
        _arrowCommand = Tool(_shell.BeginArrow);
        _rectangleCommand = Tool(_shell.BeginRectangle);
        _highlightCommand = Tool(_shell.BeginHighlight);
        _typewriterCommand = Tool(_shell.BeginTypewriter);
        _textBoxCommand = Tool(_shell.BeginTextBox);
        _calloutCommand = Tool(_shell.BeginCallout);
        _cloudCommand = Tool(_shell.BeginCloud);
        _approvedStampCommand = Tool(_shell.BeginApprovedStamp);
        _draftStampCommand = Tool(_shell.BeginDraftStamp);
        _confidentialStampCommand = Tool(_shell.BeginConfidentialStamp);
        _finalStampCommand = Tool(_shell.BeginFinalStamp);
        _imageStampCommand = Tool(_shell.BeginImageStamp);
        _addStampCommand = new RelayCommand(AddStampAsync, () => !_busy);
        ReloadStamps();
        _documentCommands =
        [
            _saveCommand,
            _splitCommand,
            _extractCommand,
            _cropCommand,
            _bookmarkCommand,
            _lineCommand,
            _arrowCommand,
            _rectangleCommand,
            _highlightCommand,
            _typewriterCommand,
            _textBoxCommand,
            _calloutCommand,
            _cloudCommand,
            _approvedStampCommand,
            _draftStampCommand,
            _confidentialStampCommand,
            _finalStampCommand,
            _imageStampCommand
        ];
    }

    public string Status
    {
        get => _status;
        private set => SetField(ref _status, value);
    }

    public bool HasDocument => _hasDocument;

    public ICommand OpenCommand => _openCommand;

    public ICommand SaveCommand => _saveCommand;

    public ICommand SplitCommand => _splitCommand;

    public ICommand ExtractCommand => _extractCommand;

    public ICommand CropCommand => _cropCommand;

    public ICommand BookmarkCommand => _bookmarkCommand;

    public ICommand LineCommand => _lineCommand;

    public ICommand ArrowCommand => _arrowCommand;

    public ICommand RectangleCommand => _rectangleCommand;

    public ICommand HighlightCommand => _highlightCommand;

    public ICommand TypewriterCommand => _typewriterCommand;

    public ICommand TextBoxCommand => _textBoxCommand;

    public ICommand CalloutCommand => _calloutCommand;

    public ICommand CloudCommand => _cloudCommand;

    public ICommand ApprovedStampCommand => _approvedStampCommand;

    public ICommand DraftStampCommand => _draftStampCommand;

    public ICommand ConfidentialStampCommand => _confidentialStampCommand;

    public ICommand FinalStampCommand => _finalStampCommand;

    public ICommand ImageStampCommand => _imageStampCommand;

    public ICommand AddStampCommand => _addStampCommand;

    public ObservableCollection<LibraryStamp> LibraryStamps { get; } = new();

    public void Report(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        Status = message;
    }

    private RelayCommand Tool(Func<Task> action) => new(() => Run(action), DocumentReady);

    private bool DocumentReady() => !_busy && _hasDocument;

    private Task OpenAsync()
    {
        if (_busy)
        {
            return Task.CompletedTask;
        }

        var path = _shell.ChooseOpenPath();
        if (string.IsNullOrWhiteSpace(path))
        {
            return Task.CompletedTask;
        }

        SetBusy(true);
        try
        {
            _shell.Load(path);
            _path = path;
            SetDocument(true);
            Status = "Opened";
        }
        catch (Exception ex) when (IsHostFailure(ex))
        {
            _path = null;
            SetDocument(false);
            Status = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }

        return Task.CompletedTask;
    }

    private async Task SaveAsync()
    {
        if (!DocumentReady())
        {
            return;
        }

        var path = _shell.ChooseSavePath(_path);
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        byte[] bytes;
        try
        {
            bytes = _shell.DocumentBytes();
        }
        catch (Exception ex) when (IsHostFailure(ex))
        {
            Status = ex.Message;
            return;
        }

        ArgumentNullException.ThrowIfNull(bytes);
        SetBusy(true);
        try
        {
            await File.WriteAllBytesAsync(path, bytes);
            _path = path;
            Status = "Saved";
        }
        catch (Exception ex) when (IsHostFailure(ex))
        {
            Status = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private Task SplitAsync()
    {
        if (!DocumentReady())
        {
            return Task.CompletedTask;
        }

        try
        {
            var files = _shell.Split();
            ArgumentNullException.ThrowIfNull(files);
            Status = "Split " + files.Count.ToString(CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsHostFailure(ex))
        {
            Status = ex.Message;
        }

        return Task.CompletedTask;
    }

    private Task ExtractAsync()
    {
        if (!DocumentReady())
        {
            return Task.CompletedTask;
        }

        var path = _shell.ChooseExtractPath(_path);
        if (string.IsNullOrWhiteSpace(path))
        {
            return Task.CompletedTask;
        }

        try
        {
            _shell.Extract(path);
            Status = "Extracted";
        }
        catch (Exception ex) when (IsHostFailure(ex))
        {
            Status = ex.Message;
        }

        return Task.CompletedTask;
    }

    private async Task Run(Func<Task> action)
    {
        if (!DocumentReady())
        {
            return;
        }

        try
        {
            await action();
        }
        catch (Exception ex) when (IsHostFailure(ex))
        {
            Status = ex.Message;
        }
    }

    private static bool IsHostFailure(Exception ex)
    {
        if (ex is ObjectDisposedException or ArgumentNullException)
        {
            return false;
        }

        return ex is IOException
            or UnauthorizedAccessException
            or InvalidDataException
            or InvalidOperationException
            or NotSupportedException
            or FormatException
            or ArgumentException;
    }

    private void SetDocument(bool value)
    {
        if (!SetField(ref _hasDocument, value, nameof(HasDocument)))
        {
            return;
        }

        RaiseDocumentCommands();
    }

    private async Task AddStampAsync()
    {
        if (_busy)
        {
            return;
        }

        var path = _shell.ChooseStampFile();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            var bytes = await File.ReadAllBytesAsync(path);
            _stamps.Add(Path.GetFileNameWithoutExtension(path), bytes);
            ReloadStamps();
            Status = "Stamp added";
        }
        catch (Exception ex) when (IsHostFailure(ex))
        {
            Status = ex.Message;
        }
    }

    private void ReloadStamps()
    {
        LibraryStamps.Clear();
        _placeCommands.Clear();
        foreach (var entry in _stamps.Load())
        {
            var pdf = entry.Pdf;
            var command = new RelayCommand(() => Run(() => _shell.BeginPdfStamp(pdf)), DocumentReady);
            _placeCommands.Add(command);
            LibraryStamps.Add(new LibraryStamp(entry.Name, command));
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _openCommand.RaiseCanExecuteChanged();
        _addStampCommand.RaiseCanExecuteChanged();
        RaiseDocumentCommands();
    }

    private void RaiseDocumentCommands()
    {
        foreach (var command in _documentCommands)
        {
            command.RaiseCanExecuteChanged();
        }

        foreach (var command in _placeCommands)
        {
            command.RaiseCanExecuteChanged();
        }
    }
}
