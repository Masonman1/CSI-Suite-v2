Last completed: When mouse capture is lost, cancel any active markup move and any active callout tip drag. PointerMove must not continue to drive them after capture is gone. No change to normal drag behavior, tool cursors, view-state sync, or other tools. Visible behavior of every other surface element must remain identical to the current rewrite/viewer-surface state.
Next allowed: stay on rewrite/viewer-surface for the next packet; do not merge.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/PageSurface.cs
Deviation: none
