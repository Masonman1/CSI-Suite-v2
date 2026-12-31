Success: Wire bookmark outline edit buttons to PdfBookmark and PdfOutlineWriter
Files: src/Libs/PdfViewer.Tests/BookmarkContextMenuTests.cs, src/Libs/PdfViewer.Tests/BookmarkEditTests.cs, src/Libs/PdfViewer/PdfBookmark.cs, src/Libs/PdfViewer/Surface/ChromeNavigationSync.cs, src/Libs/PdfViewer/Surface/ChromeState.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: each outline edit saves the whole document through SaveAsync, which includes live markup and inserted pages; the outline-write lock is per session (DocumentSession.WritingBookmarks); the Go to bookmark context menu and its tests were removed.
Notes for next session:
- Bookmark buttons write through DocumentSession.WriteBookmarksAsync and PdfOutlineWriter, then refresh the tree from the written file.
- ChromeState.ApplyBookmarks disables the bar only while the focused session's WritingBookmarks task is in flight.
- Nested first-click still skips FocusPage while the bookmark tree has keyboard focus.
