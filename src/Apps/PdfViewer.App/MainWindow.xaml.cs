using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Common.Core;
using Microsoft.Win32;
using PdfViewer;

namespace PdfViewer.App;

public partial class MainWindow : Window, IPdfHostShell
{
    private const string PdfFilter = "PDF files (*.pdf)|*.pdf";
    private const string ImageFilter = "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp";
    private const string DefaultFileName = "document.pdf";

    private readonly UIPersistence _persistence;
    private readonly WindowPlacement _placement;
    private readonly MainWindowViewModel _viewModel;

    public MainWindow(UIPersistence persistence, WindowPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(placement);
        InitializeComponent();
        _persistence = persistence;
        _placement = placement;
        ApplyPlacement(placement);
        _viewModel = new MainWindowViewModel(this);
        DataContext = _viewModel;
        Closed += OnClosed;
    }

    public void Report(string message) => _viewModel.Report(message);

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
        ChoosePdfTarget(currentPath, "Save", FileNameOrDefault(currentPath, DefaultFileName));

    string? IPdfHostShell.ChooseExtractPath(string? currentPath) =>
        ChoosePdfTarget(currentPath, "Extract", ExtractFileName(currentPath));

    void IPdfHostShell.Load(string path) => Viewer.Load(path);

    byte[] IPdfHostShell.DocumentBytes() => Viewer.Save();

    void IPdfHostShell.BeginCrop() => Viewer.BeginCrop();

    void IPdfHostShell.AddBookmark() => Viewer.AddBookmark(null, PdfBookmark.DefaultTitle, Viewer.CurrentPage);

    void IPdfHostShell.BeginLine() => Viewer.BeginLine();

    void IPdfHostShell.BeginRectangle() => Viewer.BeginRectangle();

    void IPdfHostShell.BeginTypewriter() => Viewer.BeginTypewriter();

    void IPdfHostShell.BeginTextBox() => Viewer.BeginTextBox();

    void IPdfHostShell.BeginApprovedStamp() => Viewer.BeginApprovedStamp();

    void IPdfHostShell.BeginDraftStamp() => Viewer.BeginDraftStamp();

    void IPdfHostShell.BeginConfidentialStamp() => Viewer.BeginConfidentialStamp();

    void IPdfHostShell.BeginFinalStamp() => Viewer.BeginFinalStamp();

    void IPdfHostShell.BeginImageStamp()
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
        Viewer.BeginImageStamp(image);
    }

    IReadOnlyList<string> IPdfHostShell.Split() => Viewer.SplitByPage();

    void IPdfHostShell.Extract(string path) => Viewer.ExtractPages(path, Viewer.CurrentPage);

    private async void OnClosed(object? sender, EventArgs e)
    {
        Closed -= OnClosed;
        var bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;
        var state = WindowState.ToString();
        Viewer.Dispose();
        await _placement.SaveAsync(_persistence, bounds.Left, bounds.Top, bounds.Width, bounds.Height, state);
    }

    private void ApplyPlacement(WindowPlacement placement)
    {
        if (placement.Width > 0)
        {
            Width = placement.Width;
        }

        if (placement.Height > 0)
        {
            Height = placement.Height;
        }

        if (placement.HasPosition)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = placement.Left;
            Top = placement.Top;
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        if (Enum.TryParse(placement.State, out WindowState state))
        {
            WindowState = state;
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

    private static string FileNameOrDefault(string? currentPath, string fallback)
    {
        if (string.IsNullOrWhiteSpace(currentPath))
        {
            return fallback;
        }

        var name = Path.GetFileName(currentPath);
        return name.Length == 0 ? fallback : name;
    }

    private static string ExtractFileName(string? currentPath)
    {
        if (string.IsNullOrWhiteSpace(currentPath))
        {
            return "extract.pdf";
        }

        var name = Path.GetFileNameWithoutExtension(currentPath);
        return name.Length == 0 ? "extract.pdf" : name + " extract.pdf";
    }
}
