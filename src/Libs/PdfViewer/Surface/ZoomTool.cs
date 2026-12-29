using System.Windows;
using System.Windows.Input;

namespace PdfViewer;

internal static class ZoomTool
{
    private const string ZoomInResource = "pack://application:,,,/PdfViewer;component/Assets/Cursors/zoom-in.cur";
    private const string ZoomOutResource = "pack://application:,,,/PdfViewer;component/Assets/Cursors/zoom-out.cur";

    private static readonly Cursor ZoomInCursor = Load(ZoomInResource);
    private static readonly Cursor ZoomOutCursor = Load(ZoomOutResource);

    internal static Cursor Matching(ModifierKeys modifiers)
    {
        return ZoomOut(modifiers) ? ZoomOutCursor : ZoomInCursor;
    }

    internal static bool ZoomOut(ModifierKeys modifiers)
    {
        return (modifiers & ModifierKeys.Shift) == ModifierKeys.Shift
            || (modifiers & ModifierKeys.Control) == ModifierKeys.Control;
    }

    private static Cursor Load(string resource)
    {
        var pack = Application.GetResourceStream(new Uri(resource, UriKind.Absolute))
            ?? throw new InvalidOperationException("The zoom cursor resource is missing.");
        using var stream = pack.Stream;
        return new Cursor(stream);
    }
}
