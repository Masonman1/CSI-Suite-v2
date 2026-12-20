Success: Cancel an active handle drag on every exit path.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/PageSurface.cs
Deviation: none
Notes for next session:
- PageSurface.Cancel clears HandleDrag even when no tool is attached, and it keeps already-applied geometry.
- Escape, tool switch, page change, page control, and lost mouse capture reach that cancel through ExitToIdle.
- A later pointer move does not continue resizing after cancel, and a completed handle drag still resizes Line, Arrow, Rectangle, Cloud, Text Box, and Callout.
