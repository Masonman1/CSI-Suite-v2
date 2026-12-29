Success: Add a crop gesture on the surface that supports an axis-aligned rectangle or a closed polyline.
Files: src/Libs/PdfViewer.Tests/CropGestureTests.cs, src/Libs/PdfViewer/Assets/Markup/crop.png, src/Libs/PdfViewer/PdfCropRewrite.cs, src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/Surface/CropTool.cs, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceTool.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceToolKind.cs, src/Libs/PdfViewer/Surface/ToolAttacher.cs, src/Libs/PdfViewer/Surface/ToolStripHighlight.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- CropTool owns rectangle-or-polyline crop input on PageSurface; Enter or double-click finishes, Esc cancels.
- PdfCropRewrite is the only rewrite owner: intersecting PDFium objects are translated onto a new page with one content stream.
- SurfaceHostWindow opens the rewritten PDF in a new unsaved tab through DocumentOpenSave; Save prompts Save As.
