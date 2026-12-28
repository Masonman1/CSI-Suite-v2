Success: Make previously highlighted text readable in continuous scroll mode, matching single-page mode.
Files: src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/ContinuousPageVisual.cs, src/Libs/PdfViewer/Surface/ContinuousPresentation.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- ContinuousPageVisual draws Highlights, then PageText.Draw, then Marks so finished highlights sit under the page text.
- DocumentPane loads fragments and vector content for highlighted continuous pages so PageText can redraw the glyphs.
- Single-page SurfacePageView highlight and strike-through order is unchanged.
