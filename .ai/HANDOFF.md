Success: Remove dead fit methods from SurfacePageView
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs
Deviation: none
Notes for next session:
- DocumentPane.FitZoom is the only fit-zoom calculation; FitWidth and ShowFitted still call it.
- SurfacePageView.FitWidth and SurfacePageView.Fit are gone, and tests no longer compute fit zoom.
- Fit-width tests assert that page width times zoom equals the view or viewport width.
