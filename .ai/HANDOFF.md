Success: PageSurface now owns the relationship to MarkupLayer. The Markup DrawingGroup is the layer’s group. Zoom and pan are applied only by setting PageSurface.Transform. No changes to PdfViewerControl or MarkupMode. No real markups yet.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface.
- PdfViewerControl and MarkupMode are unchanged.
- DocumentSession passes its document-level MarkupLayer into every PageSurface. SetZoom and Pan update the container Transform and do not replace Content.
