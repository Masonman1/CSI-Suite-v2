using System.Windows.Input;

namespace PdfViewer;

public sealed class ViewerCommands
{
    public required ICommand PanCommand { get; init; }

    public required ICommand SelectCommand { get; init; }

    public required ICommand SelectTextCommand { get; init; }

    public required ICommand ZoomToolCommand { get; init; }

    public required ICommand FirstPageCommand { get; init; }

    public required ICommand PreviousPageCommand { get; init; }

    public required ICommand NextPageCommand { get; init; }

    public required ICommand LastPageCommand { get; init; }

    public required ICommand PreviousViewCommand { get; init; }

    public required ICommand NextViewCommand { get; init; }

    public required ICommand UnsplitCommand { get; init; }

    public required ICommand SplitVerticalCommand { get; init; }

    public required ICommand SplitHorizontalCommand { get; init; }

    public required ICommand OneFullPageCommand { get; init; }

    public required ICommand ScrollingPagesCommand { get; init; }

    public required ICommand ClosePrimaryCommand { get; init; }

    public required ICommand CloseSecondaryCommand { get; init; }
}
