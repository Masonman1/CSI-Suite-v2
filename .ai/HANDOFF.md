Success: SinglePagePresentation constructor shrinks
Files: src/Libs/PdfViewer/Surface/SinglePagePresentation.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- SinglePagePresentation takes the page and root; it no longer takes pane callbacks.
- The pane tells SinglePagePresentation when to show a page, hide the surface, or fit.
- Showing a page still presents that page; fit still sizes the surface; leaving single-page still hides; position still comes from SetPosition; holds and render cancellation stay on the pane.
