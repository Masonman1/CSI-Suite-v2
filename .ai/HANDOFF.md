Success: Highlight works on the new surface using the single text-geometry source (PageFragments). Word-level bands sit under the text. No second character-box path.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App/SurfaceHostWindow.xaml, src/Apps/Playground.App/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/HighlightMarkup.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/MarkupLayer.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHighlightDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceToolKind.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface. PdfViewerControl and MarkupMode are unchanged.
- Highlight drag selects PageFragment bounds and draws those bands in the markup layer at Overlay.HighlightOpacity.
- Highlight color persists as Surface.Highlight.Color and falls back to yellow. Delete removes the selection. Move is not started.
