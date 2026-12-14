Success: Add read-only bookmarks to PdfViewerControl.
Files: src/Libs/PdfViewer/PdfBookmark.cs, src/Libs/PdfViewer/PdfOutline.cs, src/Libs/PdfViewer/PdfPageRenderer.cs, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfBookmarkTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Page is 1-based and matches CurrentPage. Null Page means the item does not open a page in this document.
- The outline column stays collapsed when Bookmarks is empty.
- GoTo actions and direct destinations resolve a page. Other actions stay in the tree with a null page.
