Success: Remove the closed-polyline crop and keep only the axis-aligned rectangle gesture.
Files: src/Libs/PdfViewer.Tests/CropGestureTests.cs, src/Libs/PdfViewer/PdfCropRewrite.cs, src/Libs/PdfViewer/Surface/BandTool.cs, src/Libs/PdfViewer/Surface/CropTool.cs, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceTool.cs, src/Libs/PdfViewer/Surface/ToolAttacher.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- CropTool owns axis-aligned rectangle crop on PageSurface; Esc cancels; Complete calls Cancel then the rewrite callback.
- PdfCropRewrite is the only rewrite owner and takes the rectangle; intersecting objects are translated onto a new page.
- SurfaceTool.ClearDrag clears drag origin and preview for CropTool and BandTool; DocumentOpenSave opens the rewritten PDF in a new unsaved tab.
