Success: Keep nested bookmark selection on first click (skip FocusPage while bookmark tree has focus)
Files: src/Libs/PdfViewer.Tests/BookmarkSelectionTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: the nested test uses in-process WPF input, which does not reproduce the WPF focus race; it passes both before and after the fix, so the fix was verified by real mouse clicks on a Debug Playground.App; keyboard focus now stays on the bookmark tree after a bookmark click.
Notes for next session:
- ShowSelectedPage skips FocusPage while CurrentBookmarkTree has keyboard focus, so a nested bookmark click keeps the child selected.
- Next/prev, thumbnail, and page-field navigation still call FocusPage because the bookmark tree is not focused then.
- BookmarkSelectionTests nested coverage uses Keyboard.Focus plus PreviewMouseLeftButtonDown and MouseLeftButtonDown on the TreeViewItem.
