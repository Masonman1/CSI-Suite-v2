using System.IO;
using System.Windows;
using System.Windows.Controls;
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
    private readonly TextBlock _fault;

    public DocumentOpenSave(
        Window window,
        DocumentSessions documents,
        ToolSwitch tools,
        DocumentPaneLayout layout,
        ChromeNavigationSync chrome,
        TextBlock fault)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(chrome);
        ArgumentNullException.ThrowIfNull(fault);
        _window = window;
        _documents = documents;
        _tools = tools;
        _layout = layout;
        _chrome = chrome;
        _fault = fault;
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
            Report(ex.Message);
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
            Report(string.Empty);
        }
        catch (IOException ex)
        {
            Report(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            Report(ex.Message);
        }
        catch (InvalidDataException ex)
        {
            Report(ex.Message);
        }
        catch (NotSupportedException ex)
        {
            Report(ex.Message);
        }
        catch (FormatException ex)
        {
            Report(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            Report(ex.Message);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Report(ex.Message);
        }
    }

    public async Task OpenDocumentAsync(string path)
    {
        if (_tools.Active is null && !await _tools.SwitchAsync(_tools.Kind))
        {
            return;
        }

        DocumentSession? session = new DocumentSession();
        session.Thumbnails.Report = Report;
        DocumentSession? opened = null;
        try
        {
            await session.LoadAsync(path);
            if (session.PageCount < FirstPage)
            {
                Report("The document has no pages.");
                return;
            }

            opened = session;
            session = null;
            _documents.Add(opened);
            _layout.AddTab(opened);
            await _layout.OpenDocumentAsync(opened);
            opened = null;
            _chrome.EnableNavigation();
            Report(string.Empty);
        }
        catch (IOException ex)
        {
            Report(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            Report(ex.Message);
        }
        catch (InvalidDataException ex)
        {
            Report(ex.Message);
        }
        catch (NotSupportedException ex)
        {
            Report(ex.Message);
        }
        catch (FormatException ex)
        {
            Report(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            Report(ex.Message);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Report(ex.Message);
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

    private void Report(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        _fault.Text = message;
    }
}
