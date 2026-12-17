Success: Spike: ClearPDF-style sharp render on settle for one page.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/CapPixelsPerPointTests.cs, src/Libs/PdfViewer.Tests/PackSetup.cs, src/Libs/PdfViewer.Tests/PageRasterCacheTests.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, src/Libs/PdfViewer/CapPixelsPerPoint.cs, src/Libs/PdfViewer/PageImageScale.cs, src/Libs/PdfViewer/PageRasterCache.cs, src/Libs/PdfViewer/PageRenderReady.cs
Deviation: PackSetup registers the WPF pack scheme before viewer tests so overlay resources load under dotnet test.
Notes for next session:
- SettleInterval is 120 ms. The current raster scales immediately; after settle the visible clip is rendered at CapPixelsPerPoint and swapped in.
- The cache key is page index plus zoom quantized to 0.001. Requested zoom is still limited by the 8× render cap before the 4096 px and 8,000,000 pixel budget.
- Zoom-lock, the page host, highlight, markups, and selection are unchanged. The sharp bitmap stays a clip on the low-res base.
