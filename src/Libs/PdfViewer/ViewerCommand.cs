using System.Windows.Input;

namespace PdfViewer;

internal sealed class ViewerCommand : ICommand
{
    private readonly Action _execute;

    public ViewerCommand(Action execute)
    {
        ArgumentNullException.ThrowIfNull(execute);
        _execute = execute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => _execute();
}
