using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace PdfViewer.Surface;

internal static class DialogFrame
{
    private const int ExtendedStyleIndex = -20;
    private const int DialogModalFrame = 0x00000001;
    private const uint NoSize = 0x0001;
    private const uint NoMove = 0x0002;
    private const uint NoZOrder = 0x0004;
    private const uint FrameChanged = 0x0020;

    public static void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.SourceInitialized += OnSourceInitialized;
    }

    public static TextBox Field()
    {
        var box = new TextBox();
        box.SetResourceReference(FrameworkElement.WidthProperty, "App.FieldWidth");
        return box;
    }

    private static void OnSourceInitialized(object? sender, EventArgs e)
    {
        if (sender is Window window)
        {
            HideIcon(window);
        }
    }

    private static void HideIcon(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        var style = GetWindowLong(hwnd, ExtendedStyleIndex);
        SetWindowLong(hwnd, ExtendedStyleIndex, style | DialogModalFrame);
        SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, NoSize | NoMove | NoZOrder | FrameChanged);
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);
}
