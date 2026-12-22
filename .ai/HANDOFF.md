Success: When mouse capture is lost, cancel any active markup move and any active callout tip drag. PointerMove must not continue to drive them after capture is gone. No change to normal drag behavior, tool cursors, view-state sync, or other tools. Visible behavior of every other surface element must remain identical to the current rewrite/viewer-surface state.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/PageSurface.cs
Deviation: none
Notes for next session:
- Capture lost already exits through PageSurface.Cancel; Cancel now ends an active markup move and an active callout tip drag.
- After that cancel, PointerMove does not continue the move or the tip drag, and the last applied geometry stays.
- Pointer-up still completes a normal markup move or tip drag at the release point.
