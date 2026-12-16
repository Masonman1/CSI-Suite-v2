using System.Windows.Input;

namespace PdfViewer;

internal interface IPointerTool
{
    Cursor? CursorFor(PagePane pane);

    void OnActivated();

    void OnDeactivated();

    void OnPointerDown(PagePane pane, MouseButtonEventArgs e);

    void OnPointerMove(PagePane pane, MouseEventArgs e);

    void OnPointerUp(PagePane pane, MouseButtonEventArgs e);

    void OnLostCapture(PagePane pane);

    void OnWheel(PagePane pane, MouseWheelEventArgs e);

    bool TryCopy(KeyEventArgs e);
}
