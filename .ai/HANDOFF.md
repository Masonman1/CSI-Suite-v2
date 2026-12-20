Success: Use a simple preview while dragging and replace it with per-line bands on mouse-up.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs
Deviation: none
Notes for next session:
- Pointer move draws only the drag rectangle and does not group lines or compute per-line heights.
- Pointer up uses stored covers, groups intersecting fragments into lines, and commits one rectangle per line.
- The committed highlight stays behind the text; the host exits with nothing selected.
