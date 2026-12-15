Success: Viewport-first page render at 120 DPI.
Files: src/Libs/PdfViewer/PageDetailRender.cs, src/Libs/PdfViewer/PageImageScale.cs, src/Libs/PdfViewer/PdfPageRenderer.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfPageRendererTests.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- First paint is a 120 DPI viewport clip.
- Higher zoom re-renders only the visible clip.
- Crop and markup stay in page space.
