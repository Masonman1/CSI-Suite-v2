Success: Stamps work on the new surface the same way they do on the old path: PNG or PDF import, crop to content plus padding, place centered on the click, select and move.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App/SurfaceHostWindow.xaml, src/Apps/Playground.App/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/StampMarkup.cs, src/Libs/PdfViewer/Surface/StampSource.cs, src/Libs/PdfViewer/Surface/StampTool.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceToolKind.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface. PdfViewerControl and MarkupMode are unchanged.
- Stamp import accepts a PNG or PDF, converts PNG to PDF, crops to the ink plus padding, and keeps that result for repeated clicks centered on the pointer.
- The stamp tool hides the property surface. A selected stamp shows a box and moves on the existing selection path.
