Success: Fix highlight band geometry.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HighlightBand.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- Highlight bands use the fragment glyph-ink height and are centered on that ink.
- A drag hits the glyph band, so a one-line drag does not include the line above or below.
- Highlights still draw behind page text. Mouse-up exits through ExitToIdle with nothing selected.
