Success: Preserve visible portion when leaving continuous mode
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs
Deviation: none
Notes for next session:
- SinglePagePosition maps continuous AnchorPage and OffsetWithinPage onto a single-page center and zoom.
- LeaveContinuous converts while continuous is still laid out and passes that Position into PresentSingle.
- ApplyView receives the converted Position, so leaving continuous does not restore an older single-page view or fit.
