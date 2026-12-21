Success: Use the fragment box as the highlight band.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HighlightBand.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- Pointer move still draws only the drag rectangle and does not group lines.
- Pointer up includes every fragment on a line the drag crosses, even when a fragment sits outside the drag X span.
- Each line band is the union of that line’s fragment bounds; the tool does not walk the page drawing.
