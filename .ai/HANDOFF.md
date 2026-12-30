Success: Keep finished page renders on leave.
Files: src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer.Tests/TabCloseDrawingTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Finished pages are kept within the existing KeepSurfaces = 8 trim, including pages left in continuous view; tests were scoped to SurfaceTests, DocumentViewTests, TabCloseDrawingTests and ContinuousViewTests; the ContinuousViewTests ShowOneFullPage failure is pre-existing.
Notes for next session:
- DocumentSession.Abandon still cancels an unfinished render and releases that surface; a finished page stays in _pages with its drawing.
- EnsureRenderedAsync still skips RaceAsync when the surface IsRendered.
- Trim still evicts least-recently-used unheld rendered pages when more than KeepSurfaces = 8 are stored.
