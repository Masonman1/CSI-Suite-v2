Success: Add a strike-through tool that reuses the existing highlight band calculation.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App.Tests/MainWindowSurfaceTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/BandList.cs, src/Libs/PdfViewer/Surface/BandTool.cs, src/Libs/PdfViewer/Surface/HighlightMarkup.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/StrikeThroughMarkup.cs, src/Libs/PdfViewer/Surface/StrikeThroughTool.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs, src/Libs/PdfViewer/Surface/SurfaceToolKind.cs
Deviation: none
Notes for next session:
- BandTool owns the drag rectangle and calls HighlightBand.Lines; preview does not group lines.
- BandList owns band storage, validation, Bounds, HitTest, Translate, and selection adorners for highlight and strike-through.
- Strike-through is not HighlightMarkup, so it draws on Marks above text; highlight stays on Highlights behind text.
