Success: History Restore in one pane applies that historical view only to the pane that is restoring. It does not write the historical state into DocumentViewStates, so the other pane’s saved view for the page is preserved. No change to markup tools, property bars, selection range, or markup persistence.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/ViewStateHostTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs
Deviation: none
Notes for next session:
- Restore presents the historical page and ApplyView places that historical scale and center on the restoring pane only.
- Restore does not write DocumentViewStates, so the saved page view remains for the other pane.
- Pan and zoom still write the store and still update other panes showing the same page.
