Success: When one pane pans or zooms a page, any other pane currently showing the same page updates its view to match. Panes showing different pages are unaffected. ApplyView and the document store remain the single path. No change to markup tools, property bars, selection range, or markup persistence.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/ViewStateHostTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentViewStates.cs
Deviation: none
Notes for next session:
- Pan and zoom still write the shown page’s scale and center into DocumentViewStates.
- Other panes showing that same page ApplyView from the store; panes on a different page are left alone.
- ApplyView remains the single apply point and still restores a saved state or fits extents.
