Success: Continuous presentation moves out of DocumentPane
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/ContinuousPages.cs, src/Libs/PdfViewer/Surface/ContinuousPresentation.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs
Deviation: none
Notes for next session:
- ContinuousPresentation owns the continuous items, the realization, the clip release, and the scroll-to-anchor.
- DocumentPane calls ContinuousPresentation and no longer keeps its own continuous item list, Realize, ClearClip, or scroll-to-anchor logic.
- Entering continuous mode still shows the pages; scrolling still realizes the visible pages and releases the off-screen clips; leaving continuous mode still hides the view and releases the clips; the position still comes from SetPosition.
