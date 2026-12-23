Success: Add drag-to-reorder of pages in the pages panel.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/PageReorderHostTests.cs, src/Libs/PdfViewer.Tests/PageOrderTests.cs, src/Libs/PdfViewer/BookmarkDestinations.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageThumbnail.cs, src/Libs/PdfViewer/Surface/PagesPanel.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- DocumentSession owns page order. Page identity stays the original page; thumbnail snapshots, view states, and open panes stay bound to that identity.
- After a move, thumbnail labels and the page field show sequential order 1, 2, 3. Bookmark destinations remap to the new sequential page of the same content; save writes PDF page identities.
- Same-index, single-page, Escape, and drop-outside leave order unchanged. The current page identity stays selected after a valid drop.
