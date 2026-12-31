Success: Keep bookmark edits in memory; only explicit Save writes the PDF
Files: src/Libs/PdfViewer.Tests/BookmarkEditTests.cs, src/Libs/PdfViewer/Surface/ChromeState.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: the outline-write lock and the async bookmark save path from 21b14c0 were removed; close has no unsaved-changes prompt (pre-existing), so unsaved bookmark edits are lost on close just like other unsaved edits.
Notes for next session:
- Bookmark buttons call DocumentSession.SetBookmarks and MarkDirty; they do not write the PDF.
- Explicit Save is the only writer: SaveAsync maps session.Bookmarks through BookmarkDestinations.PdfPages and PdfOutlineWriter.Write.
- Nested first-click still skips FocusPage while the bookmark tree has keyboard focus.
