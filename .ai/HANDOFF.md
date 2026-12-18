Success: Add the first real markup on the new path: a rectangle that implements IMarkup, a MarkupLayer that draws it, and a minimal tool state machine that creates one on pointer down/up.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/MarkupLayer.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RectangleMarkup.cs, src/Libs/PdfViewer/Surface/RectangleTool.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface.
- PdfViewerControl and MarkupMode are unchanged.
- RectangleTool previews into the page Overlay and, on pointer up, adds one RectangleMarkup to the shared MarkupLayer and calls Rebuild. It does not own persistence or the DrawingGroup.
