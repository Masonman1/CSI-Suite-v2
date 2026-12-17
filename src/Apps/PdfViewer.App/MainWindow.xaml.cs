using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Common.Core;
using Common.UI;
using Microsoft.Win32;
using PdfViewer;

namespace PdfViewer.App;

public partial class MainWindow : Window, IPdfHostShell
{
    private const string PdfFilter = "PDF files (*.pdf)|*.pdf";
    private const string ImageFilter = "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp";
    private const string StampFilter = "Stamp files (*.png;*.pdf)|*.png;*.pdf";

    private readonly UIPersistence _persistence;
    private readonly WindowPlacement _placement;
    private readonly MainWindowViewModel _viewModel;
    private Task _placementSaved = Task.CompletedTask;

    internal Task PlacementSaved => _placementSaved;

    public MainWindow(UIPersistence persistence, WindowPlacement placement, StampLibrary stamps)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(placement);
        ArgumentNullException.ThrowIfNull(stamps);
        InitializeComponent();
        _persistence = persistence;
        _placement = placement;
        WindowBounds.Apply(this, placement);
        _viewModel = new MainWindowViewModel(this, stamps);
        DataContext = _viewModel;
        Viewer.PersistenceFault += OnPersistenceFault;
        Closed += OnClosed;
    }

    public void Report(string message) => _viewModel.Report(message);

    private void OnPersistenceFault(object? sender, PersistenceFault fault)
    {
        _viewModel.Report(fault.Exception.Message);
    }

    string? IPdfHostShell.ChooseOpenPath()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open",
            Filter = PdfFilter,
            CheckFileExists = true
        };
        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    string? IPdfHostShell.ChooseSavePath(string? currentPath) =>
        ChoosePdfTarget(currentPath, "Save", PdfTargetName.Save(currentPath));

    string? IPdfHostShell.ChooseExtractPath(string? currentPath) =>
        ChoosePdfTarget(currentPath, "Extract", PdfTargetName.Extract(currentPath));

    void IPdfHostShell.Load(string path) => Viewer.Load(path);

    byte[] IPdfHostShell.DocumentBytes() => Viewer.Save();

    void IPdfHostShell.BeginCrop() => Viewer.BeginCrop();

    void IPdfHostShell.AddBookmark() => Viewer.AddBookmark(null, PdfBookmark.DefaultTitle, Viewer.CurrentPage);

    Task IPdfHostShell.BeginLine() => Viewer.BeginLine();

    Task IPdfHostShell.BeginArrow() => Viewer.BeginArrow();

    Task IPdfHostShell.BeginRectangle() => Viewer.BeginRectangle();

    Task IPdfHostShell.BeginHighlight() => Viewer.BeginHighlight();

    Task IPdfHostShell.BeginCallout() => Viewer.BeginCallout();

    Task IPdfHostShell.BeginCloud() => Viewer.BeginCloud();

    Task IPdfHostShell.BeginTypewriter() => Viewer.BeginTypewriter();

    Task IPdfHostShell.BeginTextBox() => Viewer.BeginTextBox();

    Task IPdfHostShell.BeginApprovedStamp() => Viewer.BeginApprovedStamp();

    Task IPdfHostShell.BeginDraftStamp() => Viewer.BeginDraftStamp();

    Task IPdfHostShell.BeginConfidentialStamp() => Viewer.BeginConfidentialStamp();

    Task IPdfHostShell.BeginFinalStamp() => Viewer.BeginFinalStamp();

    async Task IPdfHostShell.BeginImageStamp()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Stamp image",
            Filter = ImageFilter,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(dialog.FileName, UriKind.Absolute);
        image.EndInit();
        await Viewer.BeginImageStamp(image);
    }

    string? IPdfHostShell.ChooseStampFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Add stamp",
            Filter = StampFilter,
            CheckFileExists = true
        };
        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    Task IPdfHostShell.BeginPdfStamp(byte[] pdf) => Viewer.BeginPdfStamp(pdf);

    IReadOnlyList<string> IPdfHostShell.Split() => Viewer.SplitByPage();

    void IPdfHostShell.Extract(string path) => Viewer.ExtractPages(path, Viewer.CurrentPage);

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
            _viewModel.Report(ex.Message);
            done.TrySetResult();
        }
        catch (Exception ex)
        {
            done.TrySetException(ex);
            throw;
        }
    }

    private string? ChoosePdfTarget(string? currentPath, string title, string fileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = PdfFilter,
            DefaultExt = ".pdf",
            AddExtension = true,
            OverwritePrompt = true,
            CheckPathExists = true,
            FileName = fileName
        };
        var directory = string.IsNullOrWhiteSpace(currentPath) ? null : Path.GetDirectoryName(currentPath);
        if (!string.IsNullOrEmpty(directory))
        {
            dialog.InitialDirectory = directory;
        }

        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    public async Task RestoreMarkupDefaultsAsync()
    {
        try
        {
            await Viewer.RestoreMarkupDefaultsAsync(_persistence);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            _viewModel.Report(ex.Message);
        }
    }
}
