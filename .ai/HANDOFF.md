Success: Add a temporary vertical offset control for highlight and strike-through so the band position can be tuned live.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/BandOffset.cs, src/Libs/PdfViewer/Surface/BandTool.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/StrikeThroughTool.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- BandOffset owns the temporary vertical offset; HighlightBand.Lines is unchanged.
- BandTool applies the offset after HighlightBand.Lines when a highlight or strike-through is created.
- Changing the properties-bar Offset box shifts existing highlight and strike-through bands and rebuilds them.
