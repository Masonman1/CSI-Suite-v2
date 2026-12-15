using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PdfViewer;

internal sealed class OutlineDrag
{
    private const string BookmarkDragFormat = "PdfViewer.Bookmark";

    private PdfBookmark? _dragBookmark;
    private Point _dragOrigin;

    public void Press(TreeView outline, MouseButtonEventArgs e, bool cropping)
    {
        if (cropping || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        _dragBookmark = OutlineHit.BookmarkUnder(e.OriginalSource);
        _dragOrigin = e.GetPosition(outline);
    }

    public void Drag(TreeView outline, MouseEventArgs e, bool cropping)
    {
        if (cropping || _dragBookmark is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var position = e.GetPosition(outline);
        if (Math.Abs(position.X - _dragOrigin.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(position.Y - _dragOrigin.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var bookmark = _dragBookmark;
        _dragBookmark = null;
        var data = new DataObject();
        data.SetData(BookmarkDragFormat, bookmark, false);
        DragDrop.DoDragDrop(outline, data, DragDropEffects.Move);
    }

    public void Release(MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            _dragBookmark = null;
        }
    }

    public void DragOver(DragEventArgs e, IReadOnlyList<PdfBookmark> bookmarks, bool blocked)
    {
        e.Effects = Effect(e, bookmarks, blocked);
        e.Handled = true;
    }

    public void Drop(
        DragEventArgs e,
        IReadOnlyList<PdfBookmark> bookmarks,
        bool blocked,
        Action<PdfBookmark, PdfBookmark?> reparent)
    {
        if (Effect(e, bookmarks, blocked) != DragDropEffects.Move
            || e.Data.GetData(BookmarkDragFormat) is not PdfBookmark bookmark)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        reparent(bookmark, OutlineHit.BookmarkUnder(e.OriginalSource));
        e.Effects = DragDropEffects.Move;
        e.Handled = true;
    }

    private static DragDropEffects Effect(DragEventArgs e, IReadOnlyList<PdfBookmark> bookmarks, bool blocked)
    {
        if (blocked || e.Data.GetData(BookmarkDragFormat) is not PdfBookmark bookmark)
        {
            return DragDropEffects.None;
        }

        return PdfBookmarkEdits.CanReparent(bookmarks, bookmark, OutlineHit.BookmarkUnder(e.OriginalSource))
            ? DragDropEffects.Move
            : DragDropEffects.None;
    }
}
