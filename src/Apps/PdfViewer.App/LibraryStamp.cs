using System.Windows.Input;

namespace PdfViewer.App;

public sealed class LibraryStamp
{
    public LibraryStamp(string name, ICommand placeCommand)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(placeCommand);
        Name = name;
        PlaceCommand = placeCommand;
    }

    public string Name { get; }

    public ICommand PlaceCommand { get; }
}
