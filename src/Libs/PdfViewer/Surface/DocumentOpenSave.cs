using System.IO;
using System.Windows;
using Common.Core;
using Microsoft.Win32;

namespace PdfViewer;

internal sealed class DocumentOpenSave
{
    private const int FirstPage = 1;
    private const string PdfFilter = "PDF files (*.pdf)|*.pdf";

    private readonly Window _window;
    private readonly DocumentSessions _documents;
    private readonly ToolSwitch _tools;
    private readonly DocumentPaneLayout _layout;
    private readonly ChromeNavigationSync _chrome;
    private readonly Func<Task> _persisting;
    private readonly Action<string> _report;

    public DocumentOpenSave(
        Window window,
        DocumentSessions documents,
        ToolSwitch tools,
        DocumentPaneLayout layout,
        ChromeNavigationSync chrome,
        Func<Task> persisting,
        Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(chrome);
        ArgumentNullException.ThrowIfNull(persisting);
        ArgumentNullException.ThrowIfNull(report);
        _window = window;
        _documents = documents;
        _tools = tools;
        _layout = layout;
        _chrome = chrome;
        _persisting = persisting;
        _report = report;
    }

    public async Task OpenAsync()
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

    public async Task SaveAsync()
    {
        if (_layout.FocusSession is not DocumentSession session || string.IsNullOrWhiteSpace(session.Path))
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

    public async Task OpenDocumentAsync(string path)
    {
        if (_tools.Active is null && !await _tools.SwitchAsync(_tools.Kind, _persisting()))
        {
            return;
        }

        DocumentSession? session = new DocumentSession();
        session.Thumbnails.Report = _report;
        DocumentSession? opened = null;
        try
        {
            await session.LoadAsync(path);
            if (session.PageCount < FirstPage)
            {
                _report("The document has no pages.");
                return;
            }

            opened = session;
            session = null;
            _documents.Add(opened);
            _layout.AddTab(opened);
            await _layout.OpenDocumentAsync(opened);
            _chrome.EnableNavigation();
            opened = null;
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
            if (opened is not null)
            {
                _layout.Finish(opened);
                _layout.ShowRemaining();
            }

            session?.Dispose();
        }
    }
}
