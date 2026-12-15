Last completed: Show each page immediately at 72 DPI, then replace that bitmap with a 144 DPI render without changing layout size.
Next allowed: No PDF feature until a plan asks for one.
Files: src/Libs/PdfViewer/PdfPageRenderer.cs, src/Libs/PdfViewer/PageDetailRender.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Detail render is sliced on the UI thread because PDFium allows only one API call at a time.
