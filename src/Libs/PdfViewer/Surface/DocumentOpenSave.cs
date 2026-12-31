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
    private readonly Func<Func<Task>, Task> _persist;
    private readonly UIPersistence _store;
    private readonly Action<string> _report;

    public DocumentOpenSave(
        Window window,
        DocumentSessions documents,
        ToolSwitch tools,
        DocumentPaneLayout layout,
        Func<Func<Task>, Task> persist,
        UIPersistence store,
        Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(persist);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(report);
        _window = window;
        _documents = documents;
        _tools = tools;
        _layout = layout;
        _persist = persist;
        _store = store;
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
        if (_layout.FocusSession is not DocumentSession session)
        {
            return;
        }

        try
        {
            if (string.IsNullOrWhiteSpace(session.Path))
            {
                var dialog = new SaveFileDialog
                {
                    Title = "Save As",
                    Filter = PdfFilter,
                    AddExtension = true,
                    DefaultExt = ".pdf"
                };
                if (dialog.ShowDialog(_window) != true)
                {
                    return;
                }

                session.AssignPath(dialog.FileName);
            }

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

    public Task OpenDocumentAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return OpenSessionAsync(session => session.LoadAsync(path));
    }

    public Task OpenCropAsync(DocumentSession session, int page, Rect crop)
    {
        ArgumentNullException.ThrowIfNull(session);
        return OpenSessionAsync(opened =>
        {
            var rewritten = PdfCropRewrite.Rewrite(session.RequirePdf(), page, crop);
            return opened.LoadBytesAsync(rewritten);
        });
    }

    public Task OpenExtractAsync(DocumentSession session, IReadOnlyList<int> visualPages, string name)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(visualPages);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return OpenSessionAsync(async opened =>
        {
            var copied = session.Extract(visualPages);
            await opened.LoadBytesAsync(copied).ConfigureAwait(true);
            opened.AssignTitle(name);
        });
    }

    public async Task OpenSessionAsync(Func<DocumentSession, Task> load)
    {
        ArgumentNullException.ThrowIfNull(load);
        if (_tools.Active is null)
        {
            _tools.ExitToIdle();
        }

        DocumentSession? session = new DocumentSession();
        session.Thumbnails.Report = _report;
        DocumentSession? opened = null;
        try
        {
            await load(session);
            if (session.PageCount < FirstPage)
            {
                _report("The document has no pages.");
                return;
            }

            opened = session;
            session = null;
            _documents.Add(opened);
            await _layout.OpenDocumentAsync(opened);
            var openedPath = opened.Path;
            opened = null;
            if (!string.IsNullOrWhiteSpace(openedPath))
            {
                await _persist(() => RecentFiles.RecordAsync(_store, openedPath));
            }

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
        catch (ArgumentException ex)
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
