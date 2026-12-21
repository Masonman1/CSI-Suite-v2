Success: Fix multi-line highlight selection and vertical alignment.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HighlightBand.cs
Deviation: none
Notes for next session:
- Pointer move still draws only the drag rectangle and does not group lines or compute per-line heights.
- Pointer up includes every fragment on a line the drag crosses, even when a fragment sits outside the drag X span.
- Each line band uses the fragment bounds bottom as the vertical anchor and that line’s font size; descenders do not pull the band lower.
