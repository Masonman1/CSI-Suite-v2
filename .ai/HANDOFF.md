Success: Add drag-to-reorder of pages and drag-and-drop of external PDF files into the pages panel, both using the same insertion line.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/PageReorderHostTests.cs, src/Libs/PdfViewer.Tests/PageInsertTests.cs, src/Libs/PdfViewer.Tests/PageOrderTests.cs, src/Libs/PdfViewer/BookmarkDestinations.cs, src/Libs/PdfViewer/PdfPageImport.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageOrder.cs, src/Libs/PdfViewer/Surface/PagesPanel.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/ThumbnailQueue.cs
Deviation: none
Notes for next session:
- DocumentSession owns page order. Internal drop moves a page; a single external PDF drop appends that file's pages and inserts their new identities at the insertion index.
- After a move or insert, thumbnail labels show sequential order 1, 2, 3. Existing snapshots stay bound to page identity. Bookmark destinations keep pointing at the same content; imported bookmarks are spliced in at the insertion point.
- Same-index, single-page, Escape, drop-outside, and non-single-PDF drops leave the document unchanged. The current page identity stays selected after a valid drop.
