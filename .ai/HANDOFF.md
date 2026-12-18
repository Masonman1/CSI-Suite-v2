Success: DocumentSession.Load opens the PDF using the existing VectorPage / PdfPageRenderer path and creates one PageSurface per page. Each PageSurface renders its page into the Content DrawingGroup. Markup and Overlay groups stay empty. No changes to PdfViewerControl or MarkupMode.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/VectorPage.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface.
- PdfViewerControl and MarkupMode are unchanged.
- Load opens with VectorPage, reads bookmarks with PdfPageRenderer, and renders each page into PageSurface.Content. Markup, Overlay, Save, HitTest, and Rebuild stay empty. Page cache keys are 1-based.
