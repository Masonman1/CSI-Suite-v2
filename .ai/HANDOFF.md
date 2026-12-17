Success: Replace the page load and render path in the viewer host with Lxman PdfLibrary.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/CapPixelsPerPointTests.cs, src/Libs/PdfViewer.Tests/MarkupHighlightTests.cs, src/Libs/PdfViewer.Tests/PageRasterCacheTests.cs, src/Libs/PdfViewer.Tests/PdfBookmarkTests.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, src/Libs/PdfViewer/CapPixelsPerPoint.cs, src/Libs/PdfViewer/PageDetailRender.cs, src/Libs/PdfViewer/PageImageScale.cs, src/Libs/PdfViewer/PagePane.cs, src/Libs/PdfViewer/PageRasterCache.cs, src/Libs/PdfViewer/PageRenderReady.cs, src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/VectorPage.cs
Deviation: none
Notes for next session:
- VectorPage loads Lxman.PdfLibrary 2.6.9 and renders each page with RenderToDrawing at DipScale (96/72). PageImageScale only scales that DrawingGroup.
- The raster settle path is gone. PDFium still owns bookmarks, crop, text extraction, and page count.
- Markup, selection, and the property bar stay on the page host. Their alignment to the drawing is the next packet.
