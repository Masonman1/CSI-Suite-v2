Success: Add a line markup and tool on the existing surface path. Create, select, and move work the same way they do for rectangles. The host can switch between rectangle and line.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App/SurfaceHostWindow.xaml, src/Apps/Playground.App/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/LineMarkup.cs, src/Libs/PdfViewer/Surface/LineTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RectangleMarkup.cs, src/Libs/PdfViewer/Surface/RectangleTool.cs, src/Libs/PdfViewer/Surface/SurfaceHandle.cs, src/Libs/PdfViewer/Surface/SurfaceTool.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface.
- PdfViewerControl and MarkupMode are unchanged. The host defaults to rectangle and can switch to line.
- Dragging a line translates both endpoints. Endpoint handles select and do not reshape.
