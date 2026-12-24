Success: Clamp within-page offset only inside SetPosition
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ViewportPagesTests.cs, src/Libs/PdfViewer.Tests/WithinPageOffsetTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/ViewportPages.cs
Deviation: none
Notes for next session:
- DocumentPane.SetPosition is the only writer of position and the only caller of WithinPageOffset.Clamp.
- ZoomContinuous, ContinuousPosition, SinglePagePosition, ViewportPages.Anchor, and ViewportPages.OffsetOf produce or read the raw OffsetWithinPage.
- An offset past the bottom of a page is still stored and applied as that page bottom.
