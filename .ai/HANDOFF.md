Success: Single zoom-calculation owner for fit commands
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs
Deviation: none
Notes for next session:
- DocumentPane.FitZoom is the only fit-zoom calculation; FitWidth, FitContinuousWidth, and ShowFitted call it, build Position, and SetPosition once.
- FitZoom never reads PageViewState. Width-only uses viewport width over page width; fit-both uses the smaller of the two ratios.
- ContinuousZoom returns the stored zoom or 1 and does not compute a fit.
