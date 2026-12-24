Success: Preserve page center when entering continuous mode from single-page
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs
Deviation: none
Notes for next session:
- ContinuousPosition maps the single-page visible center onto OffsetWithinPage; offset 0 is no longer used when entering from single-page.
- EnterContinuousAsync lays out Continuous, ContinuousPosition builds the Position, and SetPosition writes it once.
- A stored continuous Position still restores AnchorPage and OffsetWithinPage unchanged.
