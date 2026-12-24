Success: Release off-screen continuous clips without window-wide LayoutUpdated
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/ContinuousPageVisual.cs
Deviation: none
Notes for next session:
- ContinuousPageVisual.ClearClip is the only release of its clip bitmap and PageSurface.
- ContinuousPages scroll and realize call Show, which releases an off-screen visual; LayoutUpdated is not used.
- DocumentSession.Trim can drop a released page surface after the visual no longer holds it.
