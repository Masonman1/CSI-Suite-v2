Success: Each render owns its own completion signal
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/SinglePagePresentation.cs
Deviation: none
Notes for next session:
- BeginRender returns the token and the completion signal that belong only to that render; EndRender completes the signal it was given.
- An older render finishing cannot complete a newer render’s signal, and a newer render starting cannot lose the older render’s signal.
- Showing a page still holds the page and cancels the previous render; leaving the page still drops the hold; fit width and fit page still size the surface to the viewport; the position still comes from SetPosition.
