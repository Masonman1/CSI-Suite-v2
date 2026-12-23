Success: Persist and restore per-pane DocumentViewState.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/ViewStateHostTests.cs, src/Libs/PdfViewer.Tests/DocumentViewStoreTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentViewState.cs, src/Libs/PdfViewer/Surface/DocumentViewStore.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- UIPersistence stores each pane DocumentViewState under View.{pane}.{session path}.
- Rebinding a pane loads that pane-and-session view, or the default fitted page 1.
- Page, zoom, center, and markup overlays resolve from the pane DocumentViewState.
