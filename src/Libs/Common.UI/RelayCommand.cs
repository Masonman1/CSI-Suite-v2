using System.Windows.Input;

namespace Common.UI;

public sealed class RelayCommand : ICommand
{
    private readonly Func<Task> _execute;
    private readonly Func<bool> _canExecute;

    public RelayCommand(Func<Task> execute, Func<bool> canExecute)
    {
        ArgumentNullException.ThrowIfNull(execute);
        ArgumentNullException.ThrowIfNull(canExecute);
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute();

    public void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
        {
            return;
        }

        var task = _execute();
        if (!task.IsCompleted)
        {
            task.GetAwaiter().OnCompleted(() => task.GetAwaiter().GetResult());
            return;
        }

        task.GetAwaiter().GetResult();
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
