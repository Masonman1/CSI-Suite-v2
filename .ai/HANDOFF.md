Success: Remove live same-page view sync. A pan or zoom in one pane must not move the other pane, even when both panes show the same page. DocumentViewStates still records the view for restore-on-navigate. No change to markup tools, selection range, splitters, or cursors. Visible behavior of every other surface element must remain identical to the current rewrite/viewer-surface state.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/ViewStateHostTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentViewStates.cs
Deviation: none
Notes for next session:
- Pan or zoom still writes DocumentViewStates for the page being shown. Other panes are not updated from that write.
- ApplyView still restores a saved page view when a pane shows or returns to that page.
- History restore still applies only to the restoring pane and does not write DocumentViewStates.
