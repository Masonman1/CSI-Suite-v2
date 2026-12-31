using System.Windows;
using Common.Core;

namespace Common.UI;

public static class WindowBounds
{
    public static (double Left, double Top, double Width, double Height, string State) Read(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        var bounds = window.WindowState == WindowState.Normal
            ? new Rect(window.Left, window.Top, window.Width, window.Height)
            : window.RestoreBounds;
        return (bounds.Left, bounds.Top, bounds.Width, bounds.Height, window.WindowState.ToString());
    }

    public static (double Left, double Top, double Width, double Height) Finite(
        double left,
        double top,
        double width,
        double height,
        WindowPlacement stored)
    {
        ArgumentNullException.ThrowIfNull(stored);
        if (!double.IsFinite(left) || !double.IsFinite(top))
        {
            left = stored.Left;
            top = stored.Top;
        }

        if (!double.IsFinite(width) || width <= 0)
        {
            width = stored.Width;
        }

        if (!double.IsFinite(height) || height <= 0)
        {
            height = stored.Height;
        }

        return (left, top, width, height);
    }

    public static void ApplyBounds(Window window, WindowPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(placement);
        if (placement.Width > 0)
        {
            window.Width = placement.Width;
        }

        if (placement.Height > 0)
        {
            window.Height = placement.Height;
        }

        if (placement.HasPosition)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = placement.Left;
            window.Top = placement.Top;
        }
        else
        {
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        window.WindowState = WindowState.Normal;
    }

    public static void ApplyState(Window window, WindowPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(placement);
        if (Enum.TryParse(placement.State, out WindowState state))
        {
            window.WindowState = state;
        }
    }
}
