Success: SinglePagePresentation no longer mutates DocumentPane
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/SinglePagePresentation.cs
Deviation: none
Notes for next session:
- SinglePagePresentation no longer holds a DocumentPane reference and no longer writes Held, Render, or RenderWork.
- DocumentPane is the only writer of its hold set and render-cancellation state; it passes callbacks and receives Leaving, Holding, and PageChanged from SinglePagePresentation.
- Showing a page still holds the page and cancels the previous render; leaving the page still drops the hold; fit width and fit page still size the surface to the viewport; the position still comes from SetPosition.
