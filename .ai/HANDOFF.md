Success: Add an interactive crop rectangle to PdfViewerControl.
Files: src/Libs/PdfViewer/CropSession.cs, src/Libs/PdfViewer/CropOverlay.cs, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/CropSessionTests.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- BeginCrop is the only crop entry. CropConfirmed reports page space (top-left, Y down, DIPs at zoom 1) for CurrentPage.
- Crop mode uses left-drag on the page. Left-drag pan returns after Enter or Escape. Wheel zoom and scrollbars stay active.
- PdfViewerControl remains the only public type.
