Success: Make highlights draw behind the text, center vertically on the glyphs, and exit without selection.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/HighlightBand.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/MarkupLayer.cs, src/Libs/PdfViewer/Surface/PageDrawing.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/PageText.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs
Deviation: none
Notes for next session:
- HighlightBand.Cover centers each word band on the rendered glyph ink; drag still selects words by PageFragment.Bounds.
- SurfacePageView draws highlight bands, then redraws page text, then other markups. Bitmap pages skip the text redraw.
- A committed highlight exits through ExitToIdle and clears selection. Near-zero or empty drags leave the Highlight tool active.
