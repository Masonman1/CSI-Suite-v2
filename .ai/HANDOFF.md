Success: Keep markups locked to the page at every zoom, including zoom-out past extents.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupTests.cs, src/Libs/PdfViewer.Tests/MarkupZoomTests.cs, src/Libs/PdfViewer/ArrowFigure.cs, src/Libs/PdfViewer/MarkupOverlay.cs, src/Libs/PdfViewer/PageImageScale.cs, src/Libs/PdfViewer/PageSlot.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/StampMarkupLayout.cs, src/Libs/PdfViewer/TextMarkupEditor.cs
Deviation: none
Notes for next session:
- PageSlot uses the page size and PageImageScale.ZoomTransform, the same zoom transform as the page image. MarkupOverlay draws in page coordinates inside that slot.
- Handles are drawn at screen size divided by zoom so they stay a constant size on screen.
- The text editor stays hit-testable. Close updates layout and calls Mouse.PrimaryDevice.Synchronize so the next press at that page point is delivered.
