Success: Clamp within-page offset to the page
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/ViewportPagesTests.cs, src/Libs/PdfViewer.Tests/WithinPageOffsetTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/ViewportPages.cs, src/Libs/PdfViewer/Surface/WithinPageOffset.cs
Deviation: none
Notes for next session:
- WithinPageOffset.Clamp is the only clamp for OffsetWithinPage, from 0 to page height at the current zoom.
- DocumentPane.SetPosition clamps a continuous offset before it is stored or applied.
- An offset past the bottom of a page is stored and applied as that page bottom; a negative offset stays 0.
