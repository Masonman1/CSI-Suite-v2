Success: Opening a multi-hundred-page PDF shows page 1 and leaves the UI responsive. Thumbnail production is off, continuous scroll is not entered, and open prepares page 1 only.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/PageThumb.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs
Deviation: none
Notes for next session:
- The Pages list shows page numbers only. Thumbnail production, ThumbnailAsync, and the thumbnail queue are gone.
- ScrollingPagesButton stays visible and does nothing. DocumentPane stays in single-page presentation.
- Load prepares page 1 size and renders page 1 only. A page turn renders the requested page. This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
