Success: DocumentPane owns the page-showing sequence
Files: src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/SinglePagePresentation.cs, src/Libs/PdfViewer/Surface/SinglePageStateEventArgs.cs, src/Libs/PdfViewer/Surface/SinglePageRenderEventArgs.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- Present, including the render, fragment load, tool attach, view apply, and history push, lives in DocumentPane.
- SinglePagePresentation owns the surface, the show, the hide, and the fit; its constructor takes the page and root.
- Showing a page still presents that page; fit still sizes the surface; leaving single-page still hides; position still comes from SetPosition; holds and render cancellation stay on the pane.
