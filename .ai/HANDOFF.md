Success: Zoom and pan scale a pre-rendered page bitmap instead of calling PDFium on each change.
Files: src/Libs/PdfViewer/PageImageScale.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, src/Libs/PdfViewer.Tests/PdfCropTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Zoom is a LayoutTransform on the 288 DPI bitmap so image-local points stay page DIPs.
Notes for next session:
- Load and page change rasterize once at 288 DPI. Zoom above that replaces the bitmap once after 150ms.
- Image-local points are page DIPs. Overlays still multiply by the view zoom.
- ViewerTestHost.UseDipInput keeps posted pointer coordinates in DIPs.
