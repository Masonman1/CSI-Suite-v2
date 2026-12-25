Success: DocumentPane drops its test-only continuous methods
Files: src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer.Tests/ContinuousPaneView.cs, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- DocumentPane no longer exposes continuous inspection methods or a visual-tree walk.
- ContinuousViewTests observe continuous state through ContinuousPaneView in the test project.
- Entering continuous still shows the pages, leaving still hides the view and releases the clips, fit width and fit page still size the surface to the viewport, and the position still comes from SetPosition.
