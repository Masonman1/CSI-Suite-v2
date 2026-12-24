Success: Keep narrow pages centered when switching between single-page and continuous
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/ViewportPagesTests.cs, src/Libs/PdfViewer/Surface/ContinuousPageVisual.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/ViewportPages.cs
Deviation: none
Notes for next session:
- DocumentPane.SetPosition remains the only position writer; ContinuousPageVisual centers a page that is narrower than its slot.
- ViewportPages owns continuous content width, visible center X, and centered page clip bounds.
- Wide or panned pages still keep HorizontalOffset; narrow pages stay at offset 0 and remain centered.
