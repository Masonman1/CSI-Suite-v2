Success: DocumentPaneLayout owns the decision that a registered session is no longer displayed and must be finished
Files: src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- CloseSession still Forget, remove from the document collection, and Dispose on SurfaceHostWindow; DocumentPaneLayout decides and walks, then raises Finished.
- Unsplit, window close, last-tab close, and open-failure after register all use that single Finish path.
- After a failed open, ShowRemaining rebinds a remaining tab or reports an empty pane.
