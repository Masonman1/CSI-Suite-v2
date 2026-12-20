Success: Make each highlight one continuous rectangle per line.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HighlightBand.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs
Deviation: none
Notes for next session:
- HighlightBand.Covers walks the page once when the highlight tool is created from loaded fragments.
- Pointer move and pointer up emit one rectangle per line from those stored covers and do not call PageDrawing.Visit.
- Highlights still draw behind page text. Mouse-up exits through ExitToIdle with nothing selected.
