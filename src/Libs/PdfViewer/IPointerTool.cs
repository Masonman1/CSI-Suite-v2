using System.Windows.Input;

namespace PdfViewer;

internal interface IPointerTool
{
    Cursor? Cursor { get; }

    void OnActivated();

    void OnDeactivated();

    void OnPointerDown(PagePane pane, MouseButtonEventArgs e);

    void OnPointerMove(PagePane pane, MouseEventArgs e);

    void OnPointerUp(PagePane pane, MouseButtonEventArgs e);

    void OnWheel(PagePane pane, MouseWheelEventArgs e);
}
