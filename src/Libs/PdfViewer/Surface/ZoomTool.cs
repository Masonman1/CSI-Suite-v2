using System.Windows;
using System.Windows.Input;

namespace PdfViewer;

internal static class ZoomTool
{
    private const string Resource = "pack://application:,,,/PdfViewer;component/Assets/Cursors/zoom.cur";

    internal static Cursor Cursor { get; } = Load();

    private static Cursor Load()
    {
        var resource = Application.GetResourceStream(new Uri(Resource, UriKind.Absolute))
            ?? throw new InvalidOperationException("The zoom cursor resource is missing.");
        using var stream = resource.Stream;
        return new Cursor(stream);
    }
}
