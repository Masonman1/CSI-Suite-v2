Success: DocumentPaneLayout constructor shrinks
Files: src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- DocumentPaneLayout takes the grid, primary pane, persistence, documents, split ratio, and splitter appearance; it no longer takes host callbacks.
- The host tells DocumentPaneLayout when the user opens the split, closes the split, or changes focus.
- Opening the split still shows both panes; closing the split still hides the second pane and keeps the focused document; changing focus still updates the chrome; failures still appear in the existing fault boundary.
