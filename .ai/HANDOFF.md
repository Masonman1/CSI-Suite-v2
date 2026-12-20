Success: Add the Cloud tool with the locked polygon creation model.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App.Tests/MainWindowSurfaceTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/CloudMarkup.cs, src/Libs/PdfViewer/Surface/CloudTool.cs, src/Libs/PdfViewer/Surface/ISurfaceTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/SurfaceToolKind.cs
Deviation: none
Notes for next session:
- CloudTool owns the polygon gesture: click vertices, close near the start, double-click, or Enter. CloudMarkup owns vertices, scalloped drawing, hit-test, handles, and translate.
- Successful commit still raises Committed so PageSurface selects the cloud, then the host ExitToIdle path keeps that selection. Escape while pending cancels only the current pane and stays in the Cloud tool.
- Property-bar stroke changes before the first vertex write Cloud defaults. After commit they update the selected CloudMarkup through the existing stroke path.
