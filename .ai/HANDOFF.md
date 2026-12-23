Success: Replace dual position writes with a single Position value and a single SetPosition writer on the pane.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/DocumentViewStoreTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentViewState.cs, src/Libs/PdfViewer/Surface/DocumentViewStore.cs, src/Libs/PdfViewer/Surface/Position.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/ViewHistory.cs
Deviation: none
Notes for next session:
- DocumentViewState stores one Position: Mode, uniform Zoom, and either Continuous AnchorPage plus OffsetWithinPage or SinglePage Page plus Center.
- DocumentPane.SetPosition is the only writer; it updates DocumentViewState and applies ContinuousPages.ScrollTo or the single-page camera.
- History restore of a continuous record calls SetPosition and stays on the continuous surface.
