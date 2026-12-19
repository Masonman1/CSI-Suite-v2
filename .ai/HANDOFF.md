Success: Opening a large PDF shows page 1 without rendering other pages. Turning a page renders that page once. Thumbnails and text fragments do not run a second full parse on the UI thread.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/PageThumb.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/VectorPage.cs
Deviation: none
Notes for next session:
- Load still renders only page 1. A later show reuses the cached surface. Page-list rows have a fixed height, and a thumbnail is a cached raster of a visible row only.
- Fragments are read once per page and only when highlight or text-select needs them. A normal page turn does not extract text.
- Continuous scroll measures the current page, realizes the visible page and at most its neighbors, and does not build a slot for every page. This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
