Success: A rectangle created by the tool can be selected and moved. Selection shows adorners. Move updates the markup and rebuilds the layer. Creation behavior from the previous packet stays intact.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/IMarkup.cs, src/Libs/PdfViewer/Surface/MarkupMove.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RectangleMarkup.cs, src/Libs/PdfViewer/Surface/SurfaceSelection.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface.
- PdfViewerControl and MarkupMode are unchanged.
- PageSurface hit-tests before RectangleTool create. Adorners are a separate group and are not part of RectangleMarkup.Draw. Move previews in Overlay and Rebuilds MarkupLayer on pointer up.
