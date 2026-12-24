Success: Release continuous clip bitmaps and PageSurface references when scrolled off-screen or recycled
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/ContinuousPageVisual.cs
Deviation: none
Notes for next session:
- ContinuousPageVisual.ClearClip is the only release of its clip bitmap and PageSurface.
- Show releases the previous clip and surface when the visual is reused for a different page; layout releases them when the page is off-screen.
- DocumentSession.Trim can drop a released page surface after the visual no longer holds it.
