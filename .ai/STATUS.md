Last completed: Zoom and pan scale a pre-rendered page bitmap instead of calling PDFium on each change.
Next allowed: No PDF feature until a plan asks for one.
Files: src/Libs/PdfViewer/PageImageScale.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, src/Libs/PdfViewer.Tests/PdfCropTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Zoom is a LayoutTransform on the 288 DPI bitmap so image-local points stay page DIPs.
