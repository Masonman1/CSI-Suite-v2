Success: Opening a PDF must not freeze the UI. Render the current page immediately. Render other pages lazily when they are first shown.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- Load creates a PageSurface for every page and calls Render only for page 1. EnsureRendered fills one unrendered page and does nothing when that page is already rendered.
- ShowPage is the host apply point. It calls EnsureRendered, then shows the page. DrawingGroup render stays on the UI thread.
- This work is only on rewrite/viewer-surface. Do not merge it and do not open a pull request.
