Success: Single page-local horizontal rule for both modes
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/DocumentViewStoreTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer.Tests/ViewportPagesTests.cs, src/Libs/PdfViewer/Surface/ContinuousPageVisual.cs, src/Libs/PdfViewer/Surface/ContinuousPages.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/DocumentViewStore.cs, src/Libs/PdfViewer/Surface/Position.cs, src/Libs/PdfViewer/Surface/ViewportPages.cs
Deviation: none
Notes for next session:
- DocumentPane.SetPosition remains the only position writer and stores the placed page-local horizontal value.
- ViewportPages.CenterX centers a page narrower than the viewport and otherwise keeps the page-local horizontal value.
- Mode switches copy HorizontalOffset; continuous layout centers each page on its own.
