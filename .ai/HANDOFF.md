Success: Preserve horizontal position when entering continuous mode from single-page
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/DocumentViewStoreTests.cs, src/Libs/PdfViewer/Surface/ContinuousPages.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentViewStore.cs, src/Libs/PdfViewer/Surface/Position.cs
Deviation: none
Notes for next session:
- DocumentPane.SetPosition remains the only position writer; ContinuousPosition produces both vertical and horizontal offsets when entering continuous from single-page.
- ContinuousPages.ScrollTo applies both offsets from the Position passed to SetPosition.
- Position.HorizontalOffset is stored with the continuous view.
