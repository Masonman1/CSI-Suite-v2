Success: Evolve the existing stroke-tool base into the single owner of the stroke lifecycle.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/ISurfaceTool.cs, src/Libs/PdfViewer/Surface/LineTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RectangleTool.cs, src/Libs/PdfViewer/Surface/SurfaceDragTool.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/SurfaceTool.cs, src/Libs/PdfViewer/Surface/TextBoxTool.cs, src/Libs/PdfViewer/Surface/TypewriterTool.cs
Deviation: none
Notes for next session:
- SurfaceTool owns idle, awaiting start, awaiting end or dragging, preview, click-vs-drag, near-zero discard, Escape cancel, and selection after commit. Line and Rectangle only supply preview, create, and validity.
- Drag creation for Line and Rectangle is unchanged. A click that stays under the drag threshold waits for a second point. Escape while a point is pending cancels and stays in the tool.
- Text box and typewriter still use drag-create on SurfaceDragTool. This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
