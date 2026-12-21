Success: Correct the temporary vertical offset so it visibly moves both the highlight fill and the strike-through line.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/BandOffset.cs, src/Libs/PdfViewer/Surface/BandTool.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/HighlightMarkup.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/StrikeThroughMarkup.cs, src/Libs/PdfViewer/Surface/StrikeThroughTool.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs
Deviation: none
Notes for next session:
- BandOffset is a fraction of each band’s height; 0.5 is the geometric center.
- HighlightMarkup and StrikeThroughMarkup apply the offset only at draw time.
- HighlightBand.Lines and stored bands stay unchanged; changing the Offset box rebuilds existing markup.
