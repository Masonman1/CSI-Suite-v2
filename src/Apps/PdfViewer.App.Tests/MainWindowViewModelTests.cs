using System.IO;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using PdfViewer.App;
using PdfViewer.Tests;
using Xunit;

namespace PdfViewer.App.Tests;

public sealed class MainWindowViewModelTests
{
    [Fact]
    public void Constructor_rejects_a_missing_shell()
    {
        Assert.Throws<ArgumentNullException>(() => new MainWindowViewModel(null!, new StampLibrary(Path.Combine(Path.GetTempPath(), "csi-stamps"))));
        Assert.Throws<ArgumentNullException>(() => new MainWindowViewModel(new FakeShell(), null!));
    }

    [Fact]
    public void Document_commands_stay_disabled_until_a_document_is_open()
    {
        var shell = new FakeShell();
        var viewModel = Create(shell);
        Assert.True(viewModel.OpenCommand.CanExecute(null));
        Assert.False(viewModel.HasDocument);
        AssertDisabled(viewModel);

        viewModel.CropCommand.Execute(null);
        viewModel.SaveCommand.Execute(null);
        Assert.Equal(0, shell.CropCalls);
        Assert.Equal(0, shell.DocumentByteCalls);
    }

    [Fact]
    public void Cancelled_open_does_not_load()
    {
        var shell = new FakeShell { OpenPath = " " };
        var viewModel = Create(shell);
        viewModel.OpenCommand.Execute(null);
        Assert.Equal(0, shell.LoadCalls);
        Assert.False(viewModel.HasDocument);
        Assert.Equal(string.Empty, viewModel.Status);
    }

    [Fact]
    public void Open_enables_tools_and_each_tool_calls_the_shell_once()
    {
        var shell = new FakeShell { OpenPath = "a.pdf" };
        var viewModel = Create(shell);
        viewModel.OpenCommand.Execute(null);

        Assert.True(viewModel.HasDocument);
        Assert.Equal("Opened", viewModel.Status);
        Assert.Equal("a.pdf", shell.LoadedPath);
        Assert.True(viewModel.SaveCommand.CanExecute(null));
        Assert.True(viewModel.CropCommand.CanExecute(null));
        Assert.True(viewModel.BookmarkCommand.CanExecute(null));
        Assert.True(viewModel.LineCommand.CanExecute(null));
        Assert.True(viewModel.ArrowCommand.CanExecute(null));
        Assert.True(viewModel.RectangleCommand.CanExecute(null));
        Assert.True(viewModel.HighlightCommand.CanExecute(null));
        Assert.True(viewModel.TypewriterCommand.CanExecute(null));
        Assert.True(viewModel.TextBoxCommand.CanExecute(null));
        Assert.True(viewModel.CalloutCommand.CanExecute(null));
        Assert.True(viewModel.CloudCommand.CanExecute(null));
        Assert.True(viewModel.ApprovedStampCommand.CanExecute(null));
        Assert.True(viewModel.DraftStampCommand.CanExecute(null));
        Assert.True(viewModel.ConfidentialStampCommand.CanExecute(null));
        Assert.True(viewModel.FinalStampCommand.CanExecute(null));
        Assert.True(viewModel.ImageStampCommand.CanExecute(null));
        Assert.True(viewModel.SplitCommand.CanExecute(null));
        Assert.True(viewModel.ExtractCommand.CanExecute(null));

        viewModel.CropCommand.Execute(null);
        viewModel.BookmarkCommand.Execute(null);
        viewModel.LineCommand.Execute(null);
        viewModel.ArrowCommand.Execute(null);
        viewModel.RectangleCommand.Execute(null);
        viewModel.HighlightCommand.Execute(null);
        viewModel.TypewriterCommand.Execute(null);
        viewModel.TextBoxCommand.Execute(null);
        viewModel.CalloutCommand.Execute(null);
        viewModel.CloudCommand.Execute(null);
        viewModel.ApprovedStampCommand.Execute(null);
        viewModel.DraftStampCommand.Execute(null);
        viewModel.ConfidentialStampCommand.Execute(null);
        viewModel.FinalStampCommand.Execute(null);
        viewModel.ImageStampCommand.Execute(null);

        Assert.Equal(1, shell.CropCalls);
        Assert.Equal(1, shell.BookmarkCalls);
        Assert.Equal(1, shell.LineCalls);
        Assert.Equal(1, shell.ArrowCalls);
        Assert.Equal(1, shell.RectangleCalls);
        Assert.Equal(1, shell.HighlightCalls);
        Assert.Equal(1, shell.TypewriterCalls);
        Assert.Equal(1, shell.TextBoxCalls);
        Assert.Equal(1, shell.CalloutCalls);
        Assert.Equal(1, shell.CloudCalls);
        Assert.Equal(1, shell.ApprovedCalls);
        Assert.Equal(1, shell.DraftCalls);
        Assert.Equal(1, shell.ConfidentialCalls);
        Assert.Equal(1, shell.FinalCalls);
        Assert.Equal(1, shell.ImageCalls);
    }

    [Fact]
    public void Failed_open_clears_the_document_and_sets_the_status()
    {
        var shell = new FakeShell { OpenPath = "a.pdf" };
        var viewModel = Create(shell);
        viewModel.OpenCommand.Execute(null);

        shell.LoadError = new InvalidDataException("The file is not a readable PDF.");
        shell.OpenPath = "b.pdf";
        viewModel.OpenCommand.Execute(null);

        Assert.False(viewModel.HasDocument);
        Assert.Equal("The file is not a readable PDF.", viewModel.Status);
        Assert.False(viewModel.SaveCommand.CanExecute(null));
        Assert.True(viewModel.OpenCommand.CanExecute(null));
    }

    [Fact]
    public async Task Save_writes_the_document_bytes_and_not_session_markup()
    {
        var path = TempFiles.File("saved.pdf");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var document = "%PDF-session"u8.ToArray();
        var shell = new FakeShell
        {
            OpenPath = "a.pdf",
            SavePath = path,
            Bytes = document,
            MarkupNote = "SECRET-MARKUP"
        };
        try
        {
            var viewModel = Create(shell);
            viewModel.OpenCommand.Execute(null);
            viewModel.SaveCommand.Execute(null);
            await WaitFor(() => viewModel.Status == "Saved");

            var written = await File.ReadAllBytesAsync(path);
            Assert.Equal(document, written);
            Assert.DoesNotContain(shell.MarkupNote, Latin1(written));
            Assert.Equal("a.pdf", shell.SaveSuggestions[0]);

            var next = Path.Combine(Path.GetDirectoryName(path)!, "next.pdf");
            shell.SavePath = next;
            viewModel.SaveCommand.Execute(null);
            Assert.Equal(path, shell.SaveSuggestions[1]);
            await WaitFor(() => viewModel.SaveCommand.CanExecute(null) && File.Exists(next));
            Assert.Equal(document, await File.ReadAllBytesAsync(next));
            Assert.True(viewModel.HasDocument);
            Assert.True(viewModel.SaveCommand.CanExecute(null));
            Assert.True(viewModel.OpenCommand.CanExecute(null));
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Cancelled_save_does_not_read_or_write_the_document()
    {
        var shell = new FakeShell { OpenPath = "a.pdf", SavePath = " " };
        var viewModel = Create(shell);
        viewModel.OpenCommand.Execute(null);
        viewModel.SaveCommand.Execute(null);

        Assert.Equal("Opened", viewModel.Status);
        Assert.Equal(0, shell.DocumentByteCalls);
        Assert.Equal("a.pdf", shell.SaveSuggestions[0]);
    }

    [Fact]
    public async Task Failed_save_sets_the_io_message_and_leaves_the_document_open()
    {
        var blocker = TempFiles.File("blocker");
        Directory.CreateDirectory(Path.GetDirectoryName(blocker)!);
        await File.WriteAllTextAsync(blocker, "x");
        var target = Path.Combine(blocker, "out.pdf");
        string expected;
        try
        {
            await File.WriteAllBytesAsync(target, [1]);
            throw new InvalidOperationException("The blocked path should not accept a file.");
        }
        catch (IOException ex)
        {
            expected = ex.Message;
        }

        try
        {
            var shell = new FakeShell
            {
                OpenPath = "a.pdf",
                SavePath = target,
                Bytes = [1, 2, 3]
            };
            var viewModel = Create(shell);
            viewModel.OpenCommand.Execute(null);
            viewModel.SaveCommand.Execute(null);
            await WaitFor(() => viewModel.Status == expected);

            Assert.Equal(expected, viewModel.Status);
            Assert.True(viewModel.HasDocument);
            Assert.True(viewModel.SaveCommand.CanExecute(null));
            Assert.True(viewModel.OpenCommand.CanExecute(null));
        }
        finally
        {
            TempFiles.Delete(blocker);
        }
    }

    [Fact]
    public void Programming_exceptions_are_not_swallowed_by_the_host_failure_path()
    {
        var invalid = new FakeShell
        {
            OpenPath = "a.pdf",
            CropError = new InvalidOperationException("No document is open.")
        };
        var invalidView = Create(invalid);
        invalidView.OpenCommand.Execute(null);
        var invalidThrown = Assert.Throws<InvalidOperationException>(() => invalidView.CropCommand.Execute(null));
        Assert.Equal(typeof(InvalidOperationException), invalidThrown.GetType());
        Assert.Equal("No document is open.", invalidThrown.Message);
        Assert.Equal("Opened", invalidView.Status);
        Assert.True(invalidView.HasDocument);
        Assert.Equal(1, invalid.CropCalls);

        var argument = new FakeShell
        {
            OpenPath = "a.pdf",
            CropError = new ArgumentException("Crop bounds are invalid.")
        };
        var argumentView = Create(argument);
        argumentView.OpenCommand.Execute(null);
        var argumentThrown = Assert.Throws<ArgumentException>(() => argumentView.CropCommand.Execute(null));
        Assert.Equal(typeof(ArgumentException), argumentThrown.GetType());
        Assert.Equal("Crop bounds are invalid.", argumentThrown.Message);
        Assert.Equal("Opened", argumentView.Status);
        Assert.True(argumentView.HasDocument);
        Assert.Equal(1, argument.CropCalls);
    }

    [Fact]
    public void Split_reports_the_file_count()
    {
        var shell = new FakeShell { OpenPath = "a.pdf" };
        shell.SplitFiles.Add("one.pdf");
        shell.SplitFiles.Add("two.pdf");
        var viewModel = Create(shell);
        viewModel.OpenCommand.Execute(null);
        viewModel.SplitCommand.Execute(null);

        Assert.Equal("Split 2", viewModel.Status);
        Assert.Equal(1, shell.SplitCalls);
        Assert.True(viewModel.HasDocument);
    }

    [Fact]
    public void Cancelled_extract_does_not_write()
    {
        var shell = new FakeShell { OpenPath = "a.pdf", ExtractPath = null };
        var viewModel = Create(shell);
        viewModel.OpenCommand.Execute(null);
        viewModel.ExtractCommand.Execute(null);

        Assert.Equal("Opened", viewModel.Status);
        Assert.Equal(0, shell.ExtractCalls);
        Assert.Equal("a.pdf", shell.ExtractSuggestions[0]);
    }

    [Fact]
    public void Extract_sends_the_chosen_path()
    {
        var shell = new FakeShell { OpenPath = "a.pdf", ExtractPath = "out.pdf" };
        var viewModel = Create(shell);
        viewModel.OpenCommand.Execute(null);
        viewModel.ExtractCommand.Execute(null);

        Assert.Equal("Extracted", viewModel.Status);
        Assert.Equal("out.pdf", shell.ExtractedPath);
        Assert.Equal(1, shell.ExtractCalls);
    }

    [Fact]
    public void Adding_a_stamp_file_lists_it_and_survives_reload()
    {
        ViewerTestHost.Run(() =>
        {
            var directory = Path.Combine(Path.GetTempPath(), "csi-stamps-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                var pdf = PdfDocumentBuilder.Create()
                    .AddPage(new PdfSize(36, 18), page => page.AddRectangle(1, 1, 8, 8, PdfColor.FromRgb(1, 0, 0), null, 0))
                    .ToByteArray();
                var file = Path.Combine(directory, "Seal.pdf");
                File.WriteAllBytes(file, pdf);
                var shell = new FakeShell { StampFile = file, OpenPath = "a.pdf" };
                var library = new StampLibrary(Path.Combine(directory, "library"));
                var viewModel = new MainWindowViewModel(shell, library);
                Assert.True(viewModel.AddStampCommand.CanExecute(null));
                Assert.Empty(viewModel.LibraryStamps);

                viewModel.AddStampCommand.Execute(null);
                ViewerTestHost.Until(() => viewModel.Status == "Stamp added");

                var listed = Assert.Single(viewModel.LibraryStamps);
                Assert.Equal("Seal", listed.Name);
                Assert.False(listed.PlaceCommand.CanExecute(null));

                viewModel.OpenCommand.Execute(null);
                Assert.True(listed.PlaceCommand.CanExecute(null));
                listed.PlaceCommand.Execute(null);
                Assert.Equal(1, shell.PdfStampCalls);
                Assert.Equal(pdf, shell.PlacedPdf);

                var reloaded = new MainWindowViewModel(new FakeShell(), library);
                Assert.Equal("Seal", Assert.Single(reloaded.LibraryStamps).Name);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        });
    }

    [Fact]
    public void Report_sets_the_status()
    {
        var viewModel = Create(new FakeShell());
        var raised = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(viewModel.Status))
            {
                raised++;
            }
        };

        viewModel.Report("placement");
        viewModel.Report("placement");
        Assert.Equal(1, raised);
        Assert.Equal("placement", viewModel.Status);
    }

    private static MainWindowViewModel Create(FakeShell shell)
    {
        return new MainWindowViewModel(shell, new StampLibrary(Path.Combine(Path.GetTempPath(), "csi-stamps-" + Guid.NewGuid().ToString("N"))));
    }

    private static void AssertDisabled(MainWindowViewModel viewModel)
    {
        Assert.False(viewModel.SaveCommand.CanExecute(null));
        Assert.False(viewModel.CropCommand.CanExecute(null));
        Assert.False(viewModel.BookmarkCommand.CanExecute(null));
        Assert.False(viewModel.LineCommand.CanExecute(null));
        Assert.False(viewModel.ArrowCommand.CanExecute(null));
        Assert.False(viewModel.RectangleCommand.CanExecute(null));
        Assert.False(viewModel.HighlightCommand.CanExecute(null));
        Assert.False(viewModel.TypewriterCommand.CanExecute(null));
        Assert.False(viewModel.TextBoxCommand.CanExecute(null));
        Assert.False(viewModel.CalloutCommand.CanExecute(null));
        Assert.False(viewModel.CloudCommand.CanExecute(null));
        Assert.False(viewModel.ApprovedStampCommand.CanExecute(null));
        Assert.False(viewModel.DraftStampCommand.CanExecute(null));
        Assert.False(viewModel.ConfidentialStampCommand.CanExecute(null));
        Assert.False(viewModel.FinalStampCommand.CanExecute(null));
        Assert.False(viewModel.ImageStampCommand.CanExecute(null));
        Assert.False(viewModel.SplitCommand.CanExecute(null));
        Assert.False(viewModel.ExtractCommand.CanExecute(null));
    }

    private static async Task WaitFor(Func<bool> ready)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!ready())
        {
            if (DateTime.UtcNow >= deadline)
            {
                throw new TimeoutException("The view model did not settle.");
            }

            await Task.Delay(10);
        }
    }

    private static string Latin1(byte[] bytes) => System.Text.Encoding.Latin1.GetString(bytes);

    private sealed class FakeShell : IPdfHostShell
    {
        public string? OpenPath { get; set; }

        public string? SavePath { get; set; }

        public string? ExtractPath { get; set; }

        public byte[] Bytes { get; set; } = "%PDF"u8.ToArray();

        public string MarkupNote { get; set; } = string.Empty;

        public Exception? LoadError { get; set; }

        public Exception? CropError { get; set; }

        public string? LoadedPath { get; private set; }

        public List<string?> SaveSuggestions { get; } = [];

        public List<string?> ExtractSuggestions { get; } = [];

        public List<string> SplitFiles { get; } = [];

        public string? ExtractedPath { get; private set; }

        public int LoadCalls { get; private set; }

        public int DocumentByteCalls { get; private set; }

        public int CropCalls { get; private set; }

        public int BookmarkCalls { get; private set; }

        public int LineCalls { get; private set; }

        public int ArrowCalls { get; private set; }

        public int RectangleCalls { get; private set; }

        public int HighlightCalls { get; private set; }

        public int TypewriterCalls { get; private set; }

        public int TextBoxCalls { get; private set; }

        public int CalloutCalls { get; private set; }

        public int CloudCalls { get; private set; }

        public int ApprovedCalls { get; private set; }

        public int DraftCalls { get; private set; }

        public int ConfidentialCalls { get; private set; }

        public int FinalCalls { get; private set; }

        public int ImageCalls { get; private set; }

        public int SplitCalls { get; private set; }

        public int ExtractCalls { get; private set; }

        public string? ChooseOpenPath() => OpenPath;

        public string? ChooseSavePath(string? currentPath)
        {
            SaveSuggestions.Add(currentPath);
            return SavePath;
        }

        public string? ChooseExtractPath(string? currentPath)
        {
            ExtractSuggestions.Add(currentPath);
            return ExtractPath;
        }

        public void Load(string path)
        {
            LoadCalls++;
            LoadedPath = path;
            if (LoadError is not null)
            {
                throw LoadError;
            }
        }

        public byte[] DocumentBytes()
        {
            DocumentByteCalls++;
            return Bytes;
        }

        public void BeginCrop()
        {
            CropCalls++;
            if (CropError is not null)
            {
                throw CropError;
            }
        }

        public void AddBookmark() => BookmarkCalls++;

        public Task BeginLine()
        {
            LineCalls++;
            return Task.CompletedTask;
        }

        public Task BeginArrow()
        {
            ArrowCalls++;
            return Task.CompletedTask;
        }

        public Task BeginRectangle()
        {
            RectangleCalls++;
            return Task.CompletedTask;
        }

        public Task BeginHighlight()
        {
            HighlightCalls++;
            return Task.CompletedTask;
        }

        public Task BeginTypewriter()
        {
            TypewriterCalls++;
            return Task.CompletedTask;
        }

        public Task BeginTextBox()
        {
            TextBoxCalls++;
            return Task.CompletedTask;
        }

        public Task BeginCallout()
        {
            CalloutCalls++;
            return Task.CompletedTask;
        }

        public Task BeginCloud()
        {
            CloudCalls++;
            return Task.CompletedTask;
        }

        public Task BeginApprovedStamp()
        {
            ApprovedCalls++;
            return Task.CompletedTask;
        }

        public Task BeginDraftStamp()
        {
            DraftCalls++;
            return Task.CompletedTask;
        }

        public Task BeginConfidentialStamp()
        {
            ConfidentialCalls++;
            return Task.CompletedTask;
        }

        public Task BeginFinalStamp()
        {
            FinalCalls++;
            return Task.CompletedTask;
        }

        public string? StampFile { get; set; }

        public byte[]? PlacedPdf { get; private set; }

        public int PdfStampCalls { get; private set; }

        public string? ChooseStampFile() => StampFile;

        public Task BeginPdfStamp(byte[] pdf)
        {
            ArgumentNullException.ThrowIfNull(pdf);
            PdfStampCalls++;
            PlacedPdf = pdf;
            return Task.CompletedTask;
        }

        public Task BeginImageStamp()
        {
            ImageCalls++;
            return Task.CompletedTask;
        }

        public IReadOnlyList<string> Split()
        {
            SplitCalls++;
            return SplitFiles;
        }

        public void Extract(string path)
        {
            ExtractCalls++;
            ExtractedPath = path;
        }
    }
}
