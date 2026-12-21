Success: Hardcode the vertical band offset and remove the temporary control.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/BandOffset.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/HighlightMarkup.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/StrikeThroughMarkup.cs, src/Libs/PdfViewer/Surface/StrikeThroughTool.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs
Deviation: none
Notes for next session:
- HighlightMarkup and StrikeThroughMarkup draw at offset fraction 0.74.
- BandOffset.Apply remains the shift owner; stored bands and HighlightBand.Lines stay unchanged.
- The temporary Offset box and rebuild path are gone.
