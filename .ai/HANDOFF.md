Success: Replace the drag-rectangle preview with a live band preview for highlight and strike-through.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/BandTool.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/StrikeThroughTool.cs
Deviation: none
Notes for next session:
- BandTool.Show calls HighlightBand.Lines and Create(bands).Draw on each PointerMove.
- HighlightMarkup and StrikeThroughMarkup still draw at offset fraction 0.74; HighlightBand.Lines is unchanged.
- PointerUp still commits the same Lines result the preview drew.
