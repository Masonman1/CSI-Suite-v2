Success: Create rewrite branch and viewer-surface skeleton
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/IMarkup.cs, src/Libs/PdfViewer/Surface/MarkupLayer.cs, src/Libs/PdfViewer/Surface/PageSurface.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface.
- The new types are unwired. PdfViewerControl and MarkupMode are unchanged.
- Load stores a path and does not open a PDF. Save, HitTest, and Rebuild are empty.
