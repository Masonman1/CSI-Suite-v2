Success: Make the page background solid white to the edge of the page. The panel surrounding the page uses the current theme background.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs
Deviation: none
Notes for next session:
- SurfacePageView.DrawPageContent is the single apply point for the white page fill, using Overlay.PageFill and PageSurface.Size.
- PageSurface.Content still holds only the PDF drawing, so FitWidth still uses Content.Bounds.
- The document panel Border still uses App.DocumentBackground around the page.
