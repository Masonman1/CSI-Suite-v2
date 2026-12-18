Success: Rectangle and line tools each keep their own color and thickness. Defaults live in UIPersistence. Creating a markup copies the active tool’s current defaults. Editing a selected markup changes only that markup.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App/MainWindow.xaml.cs, src/Apps/Playground.App/SurfaceHostWindow.xaml, src/Apps/Playground.App/SurfaceHostWindow.xaml.cs, src/Apps/Playground.App/SurfacePageView.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/LineMarkup.cs, src/Libs/PdfViewer/Surface/LineTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RectangleMarkup.cs, src/Libs/PdfViewer/Surface/RectangleTool.cs, src/Libs/PdfViewer/Surface/StrokeMarkup.cs, src/Libs/PdfViewer/Surface/SurfaceDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceStroke.cs, src/Libs/PdfViewer/Surface/SurfaceTool.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceToolKind.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface.
- PdfViewerControl and MarkupMode are unchanged.
- Rectangle and line defaults are separate UIPersistence keys. Fallback is red, 3 pt. Editing a selected markup does not change the tool default.
