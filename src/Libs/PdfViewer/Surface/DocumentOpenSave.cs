using System.IO;
using System.Windows;
using System.Windows.Controls;
using Common.Core;
using Microsoft.Win32;

namespace PdfViewer;

internal sealed class DocumentOpenSave : IDisposable
{
    private const int FirstPage = 1;
    private const string PdfFilter = "PDF files (*.pdf)|*.pdf";

    private readonly Window _window;
    private readonly MenuItem _open;
    private readonly MenuItem _save;
    private readonly DocumentSessions _documents;
    private readonly Func<bool> _toolReady;
    private readonly Func<Task<bool>> _ensureTool;
    private readonly Action<string> _report;
    private readonly Action<DocumentSession> _addTab;
    private readonly Func<DocumentPane?> _pane;
    private readonly Action _bindSession;
    private readonly Action _enableNavigation;
    private readonly Func<DocumentSession?> _session;
    private bool _disposed;

    public DocumentOpenSave(
        Window window,
        MenuItem open,
        MenuItem save,
        DocumentSessions documents,
        Func<bool> toolReady,
        Func<Task<bool>> ensureTool,
        Action<string> report,
        Action<DocumentSession> addTab,
        Func<DocumentPane?> pane,
        Action bindSession,
        Action enableNavigation,
        Func<DocumentSession?> session)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(toolReady);
        ArgumentNullException.ThrowIfNull(ensureTool);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(addTab);
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(bindSession);
        ArgumentNullException.ThrowIfNull(enableNavigation);
        ArgumentNullException.ThrowIfNull(session);
        _window = window;
        _open = open;
        _save = save;
        _documents = documents;
        _toolReady = toolReady;
        _ensureTool = ensureTool;
        _report = report;
        _addTab = addTab;
        _pane = pane;
        _bindSession = bindSession;
        _enableNavigation = enableNavigation;
        _session = session;
        _open.Click += OnOpen;
        _save.Click += OnSave;
    }

    public async Task OpenDocumentAsync(string path)
    {
        if (!_toolReady() && !await _ensureTool())
        {
            return;
        }

        DocumentSession? session = new DocumentSession();
        session.Thumbnails.Report = _report;
        try
        {
            await session.LoadAsync(path);
            if (session.PageCount < FirstPage)
            {
                _report("The document has no pages.");
                return;
            }

            var opened = session;
            session = null;
            _documents.Add(opened);
            _addTab(opened);
            var pane = _pane();
            pane?.Select(opened);
            if (pane is not null)
            {
                await pane.Ready;
                pane.History.Clear();
                pane.History.Push(pane.Read());
            }

            _bindSession();
            _enableNavigation();
            _report(string.Empty);
        }
        catch (IOException ex)
        {
            _report(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            _report(ex.Message);
        }
        catch (InvalidDataException ex)
        {
            _report(ex.Message);
        }
        catch (NotSupportedException ex)
        {
            _report(ex.Message);
        }
        catch (FormatException ex)
        {
            _report(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _report(ex.Message);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            _report(ex.Message);
        }
        finally
        {
            session?.Dispose();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _open.Click -= OnOpen;
        _save.Click -= OnSave;
    }

    private async void OnOpen(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open",
            Filter = PdfFilter,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(_window) != true)
        {
            return;
        }

        try
        {
            await OpenDocumentAsync(dialog.FileName);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            _report(ex.Message);
        }
    }

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        if (_session() is not DocumentSession session || string.IsNullOrWhiteSpace(session.Path))
        {
            return;
        }

        try
        {
            await session.SaveAsync();
            _report(string.Empty);
        }
        catch (IOException ex)
        {
            _report(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            _report(ex.Message);
        }
        catch (InvalidDataException ex)
        {
            _report(ex.Message);
        }
        catch (NotSupportedException ex)
        {
            _report(ex.Message);
        }
        catch (FormatException ex)
        {
            _report(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _report(ex.Message);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            _report(ex.Message);
        }
    }
}
