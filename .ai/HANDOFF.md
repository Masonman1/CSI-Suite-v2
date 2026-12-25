Success: View-state persistence moves out of DocumentPane
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/DocumentViewPersistenceTests.cs, src/Libs/PdfViewer.Tests/DocumentViewStoreTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/DocumentViewPersistence.cs, src/Libs/PdfViewer/Surface/DocumentViewStore.cs
Deviation: none
Notes for next session:
- DocumentViewPersistence owns the load, the save, and the key for a pane’s DocumentViewState.
- DocumentPane calls that owner; it no longer keeps its own load, save, or key logic for the view state.
- Opening a pane still restores the saved position; closing a pane or switching tabs still saves; the position still comes from SetPosition.
