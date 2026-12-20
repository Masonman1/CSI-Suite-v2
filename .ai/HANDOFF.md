Success: Use each line’s own bottom and font size for the highlight.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs
Deviation: none
Notes for next session:
- HighlightBand.Lines still uses stored covers and gives each line that line’s lowest bottom and that line’s font size.
- Pointer move and pointer up do not walk the page drawing.
- Mixed-size lines keep their own height, bottom, and width; later lines do not reuse the first line.
