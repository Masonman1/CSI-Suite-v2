Success: Move view-state ownership from DocumentSession to the pane.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Apps/Playground.App.Tests/PageReorderHostTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App.Tests/ViewStateHostTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer.Tests/PageInsertTests.cs, src/Libs/PdfViewer.Tests/PageOrderTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/DocumentViewState.cs, src/Libs/PdfViewer/Surface/DocumentViewStates.cs
Deviation: none
Notes for next session:
- Each pane owns a DocumentViewState per bound session: current page, uniform zoom, and center.
- DocumentSession exposes content only; DocumentViewStates is gone.
- Two panes on the same session keep independent view states with no sharing.
