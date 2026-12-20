Success: Set the highlight top from the bottom minus the font size.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HighlightBand.cs
Deviation: none
Notes for next session:
- HighlightBand.Covers walks the page once when the highlight tool is created from loaded fragments.
- Pointer move and pointer up emit one rectangle per line from those stored covers and do not call PageDrawing.Visit.
- Each line rectangle keeps the lowest cover bottom; the top is that bottom minus the line font size in DIPs. Each line measures its own left and right.
