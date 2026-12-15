Success: Show each page immediately at 72 DPI, then replace that bitmap with a 144 DPI render without changing layout size.
Files: src/Libs/PdfViewer/PdfPageRenderer.cs, src/Libs/PdfViewer/PageDetailRender.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Detail render is sliced on the UI thread because PDFium allows only one API call at a time.
Notes for next session:
- Load and page change paint 72 DPI before the dispatcher runs the 144 DPI slices.
- Zoom above the bitmap on screen still waits 150ms, then renders once at the view zoom.
- A page change drops an in-flight 144 DPI result instead of applying it.
