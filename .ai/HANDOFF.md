Success: Opening a large PDF shows page 1 and does not render a thumbnail for any page that is not on screen.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- The page list is a virtualized list of page numbers. A thumbnail is drawn on the UI thread, one visible realized row at a time, and only when that row is on screen.
- Load still creates only page 1. Requesting a thumbnail does not create a PageSurface.
- This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
