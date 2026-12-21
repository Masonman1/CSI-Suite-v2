Success: Fix the two architecture violations in the highlight and strike-through band path.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/BandOffset.cs, src/Libs/PdfViewer/Surface/HighlightMarkup.cs, src/Libs/PdfViewer/Surface/MarkupLayer.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/StrikeThroughMarkup.cs
Deviation: none
Notes for next session:
- BandOffset.Apply owns OffsetFraction 0.74; HighlightMarkup and StrikeThroughMarkup call Apply(band).
- MarkupLayer.Rebuild writes Highlights and Marks only; PageSurface no longer exposes Markup.
- HighlightBand.Lines and BandTool lifecycle are unchanged.
