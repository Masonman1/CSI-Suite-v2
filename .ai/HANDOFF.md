Success: Single-page presentation moves out of DocumentPane
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/SinglePagePresentation.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- SinglePagePresentation owns the single-page surface, the show, the hide, and the fit.
- DocumentPane calls SinglePagePresentation and no longer keeps its own PresentSingle, ShowFitted, or single-page surface logic.
- Showing a page still presents that page; fit width and fit page still size the surface to the viewport; leaving single-page mode still hides the surface; the position still comes from SetPosition.
