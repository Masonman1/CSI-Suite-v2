using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using PdfViewer;

namespace Playground.App;

public partial class SurfaceHostWindow : Window
{
    private const int FirstPage = 1;
    private const string PdfFilter = "PDF files (*.pdf)|*.pdf";

    private DocumentSession? _session;

    public SurfaceHostWindow()
    {
        InitializeComponent();
        PreviewKeyDown += OnPreviewKeyDown;
        PreviewKeyUp += OnPreviewKeyUp;
        Closed += OnClosed;
    }

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open",
            Filter = PdfFilter,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        OpenDocument(dialog.FileName);
    }

    private void OpenDocument(string path)
    {
        DocumentSession? session = new DocumentSession();
        try
        {
            session.Load(path);
            if (!session.Pages.TryGetValue(FirstPage, out var page))
            {
                Fault.Text = "The document has no pages.";
                return;
            }

            page.Attach(new RectangleTool(session.Markup, page.Overlay));
            PageView.Show(page);
            var opened = session;
            session = _session;
            _session = opened;
            Fault.Text = string.Empty;
            PageView.Focus();
        }
        catch (Exception ex) when (IsOpenFailure(ex))
        {
            Fault.Text = ex.Message;
        }
        finally
        {
            session?.Dispose();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space)
        {
            return;
        }

        PageView.SetSpace(true);
        e.Handled = true;
    }

    private void OnPreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space)
        {
            return;
        }

        PageView.SetSpace(false);
        e.Handled = true;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        Closed -= OnClosed;
        _session?.Dispose();
        _session = null;
    }

    private static bool IsOpenFailure(Exception exception)
    {
        return exception is IOException
            or UnauthorizedAccessException
            or InvalidDataException
            or NotSupportedException
            or FormatException
            or InvalidOperationException;
    }
}
