Success: Raise maximum zoom and sharpen text on settle.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupHighlightTests.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, src/Libs/PdfViewer/PageImageScale.cs, src/Libs/PdfViewer/PageRenderReady.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs
Deviation: none
Notes for next session:
- Max zoom is 8, and the settle render uses the same 8× cap (768 DPI). The current raster scales or scrolls immediately; the visible clip is swapped in after SettleInterval.
- The cached clip is reused when its zoom is at least the target and it still covers the visible page rect within 1 DIP. A pan that leaves that rect renders a new clip on the same interval.
- HighlightOverlay stays behind the page image, and the clip is placed on the page rect so under-text bands stay aligned. Zoom-lock, select, move, resize, delete, and markup edits are unchanged.
