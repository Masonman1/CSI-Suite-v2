Success: Stop overlapping highlight bands on the top or bottom lines of a multi-line drag.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HighlightBand.cs
Deviation: none
Notes for next session:
- HighlightBand.Lines assigns each intersecting fragment to exactly one line; empty LineBox fragments use PageFragments.SameTextLine.
- Pointer move and pointer up still use stored covers and do not walk the page drawing.
- Top and bottom lines with empty LineBox now emit one rectangle per line, using that line’s own bottom and font size.
