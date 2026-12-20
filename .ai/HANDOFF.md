Success: Fix the two Cloud close-behavior gaps.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/CloudTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs
Deviation: none
Notes for next session:
- Double-click or Enter with fewer than 3 vertices leaves the pending cloud, preview, and Cloud tool in place so more vertices can be added.
- TryBeginEdit refuses while a Cloud is pending, so a closing double-click on a selected text markup still closes the cloud and does not start text editing.
- Commit with 3 or more vertices, Escape cancel on the current pane, Committed selection, and ExitToIdle are unchanged.
