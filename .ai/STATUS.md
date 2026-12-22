Last completed: Remove live same-page view sync. A pan or zoom in one pane must not move the other pane, even when both panes show the same page. DocumentViewStates still records the view for restore-on-navigate. No change to markup tools, selection range, splitters, or cursors. Visible behavior of every other surface element must remain identical to the current rewrite/viewer-surface state.
Next allowed: stay on rewrite/viewer-surface for the next packet; do not merge.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/ViewStateHostTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentViewStates.cs
Deviation: none
