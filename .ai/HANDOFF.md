Success: DocumentPaneLayout owns the close steps for a finished session
Files: src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- Finish Forget, removes the session from the document collection, and Disposes it inside DocumentPaneLayout.
- SurfaceHostWindow and DocumentOpenSave do not Forget, remove, or Dispose a registered session on the close path.
- Window close unwires panes, then FinishRemaining; a failed open Finishes the registered session, then ShowRemaining.
