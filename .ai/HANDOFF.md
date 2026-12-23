Success: Add drag-to-reorder of pages in the pages panel.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/PageReorderHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/PageOrderTests.cs, src/Libs/PdfViewer.Tests/ThumbnailInsertTests.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageOrder.cs, src/Libs/PdfViewer/Surface/PagesPanel.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/ThumbnailInsert.cs, src/Libs/PdfViewer/Surface/ThumbnailInsertBar.cs, src/Libs/PdfViewer/Surface/ThumbnailLayout.cs, src/Libs/PdfViewer/Surface/ThumbnailWrapPanel.cs
Deviation: none
Notes for next session:
- DocumentSession owns page order. Page identity stays the original page number; thumbnails and view states stay bound to that identity.
- PagesPanel owns the drag gesture, ghost, source dimming, and insertion bar. ThumbnailInsert maps multi-column pointer position to one linear insertion index.
- Same-index, single-page, Escape, and drop-outside leave order unchanged. The current page identity stays selected after a valid drop.
