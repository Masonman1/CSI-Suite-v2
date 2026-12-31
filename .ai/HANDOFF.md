Success: Add bookmark right-click Set to Current Page
Files: src/Libs/PdfViewer.Tests/BookmarkContextMenuTests.cs, src/Libs/PdfViewer.Tests/BookmarkEditTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: the disabled-state test uses a standalone NavigationContextMenu with canGo=false, because a real bookmark item always has a valid page while a document is open.
Notes for next session:
- CreateBookmark attaches NavigationContextMenu; the menu targets PathOf of the right-clicked item, not SelectedItem.
- Toolbar and menu share SetBookmarkDestination; CommitBookmarks reselects SelectedBookmarkPath so the prior selection stays.
- Nested first-click still skips FocusPage while the bookmark tree has keyboard focus.
