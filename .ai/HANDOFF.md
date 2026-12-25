Success: Callers stop reaching into Continuous and Single
Files: src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- DocumentPane is the only type that reads Continuous and Single.
- DocumentPaneLayout calls DocumentPane.ShowFitted; tests call DocumentPane methods for continuous and single-page operations.
- Entering continuous still shows the pages, leaving still hides the view and releases the clips, fit width and fit page still size the surface to the viewport, and the position still comes from SetPosition.
