using System.IO;
using Common.Core;
using Playground.App;
using Xunit;

namespace Playground.App.Tests;

public sealed class MainWindowViewModelTests
{
    [Fact]
    public void Note_raises_property_changed_and_ignores_the_same_value()
    {
        var viewModel = new MainWindowViewModel(new UIPersistence(NewPath()));
        var raised = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(viewModel.Note))
            {
                raised++;
            }
        };

        viewModel.Note = "alpha";
        viewModel.Note = "alpha";
        Assert.Equal(1, raised);
        Assert.Equal("alpha", viewModel.Note);
    }

    [Fact]
    public async Task Save_then_load_round_trips_the_note()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            var first = new MainWindowViewModel(store);
            first.Note = "alpha";
            first.SaveCommand.Execute(null);
            await WaitFor(() => first.Status == "Saved");
            Assert.Equal("Saved", first.Status);
            Assert.True(first.SaveCommand.CanExecute(null));
            Assert.True(first.LoadCommand.CanExecute(null));

            var second = new MainWindowViewModel(store);
            second.LoadCommand.Execute(null);
            await WaitFor(() => second.Status == "Loaded");
            Assert.Equal("alpha", second.Note);
            Assert.Equal("Loaded", second.Status);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Failed_save_sets_status_to_the_io_message_and_leaves_commands_enabled()
    {
        var blocker = Path.Combine(Path.GetTempPath(), "csi-block-" + Guid.NewGuid().ToString("N"));
        await File.WriteAllTextAsync(blocker, "x");
        try
        {
            var expected = Assert.Throws<IOException>(() => Directory.CreateDirectory(blocker)).Message;
            var viewModel = new MainWindowViewModel(new UIPersistence(Path.Combine(blocker, "ui.json")));
            viewModel.Note = "alpha";
            viewModel.SaveCommand.Execute(null);
            await WaitFor(() => viewModel.Status.Length > 0);
            Assert.Equal(expected, viewModel.Status);
            Assert.True(viewModel.SaveCommand.CanExecute(null));
            Assert.True(viewModel.LoadCommand.CanExecute(null));
        }
        finally
        {
            File.Delete(blocker);
        }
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

    private static string NewPath() =>
        Path.Combine(Path.GetTempPath(), "csi-vm-" + Guid.NewGuid().ToString("N"), "ui.json");

    private static void Delete(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
