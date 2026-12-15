using Common.UI;
using Xunit;

namespace Common.UI.Tests;

public sealed class RelayCommandTests
{
    [Fact]
    public void Constructor_rejects_null_delegates()
    {
        Assert.Throws<ArgumentNullException>(() => new RelayCommand(null!, () => true));
        Assert.Throws<ArgumentNullException>(() => new RelayCommand(() => Task.CompletedTask, null!));
    }

    [Fact]
    public void CanExecute_follows_the_predicate()
    {
        var allowed = false;
        var command = new RelayCommand(() => Task.CompletedTask, () => allowed);
        Assert.False(command.CanExecute(null));
        allowed = true;
        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public void Execute_runs_only_when_allowed()
    {
        var ran = 0;
        var allowed = false;
        var command = new RelayCommand(
            () =>
            {
                ran++;
                return Task.CompletedTask;
            },
            () => allowed);
        command.Execute(null);
        Assert.Equal(0, ran);
        allowed = true;
        command.Execute(null);
        Assert.Equal(1, ran);
    }

    [Fact]
    public void RaiseCanExecuteChanged_notifies()
    {
        var command = new RelayCommand(() => Task.CompletedTask, () => true);
        var raised = 0;
        command.CanExecuteChanged += (_, _) => raised++;
        command.RaiseCanExecuteChanged();
        Assert.Equal(1, raised);
    }
}
