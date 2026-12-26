Success: Make the “close a non-last tab in a split” sequence local so that the remaining tabs, focus change, and any session finish complete without depending on subscription order.
Files: src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- When a non-last tab is closed, DocumentPane raises TabClosed before selecting; DocumentPaneLayout selects the remaining tab, finishes a session with no remaining tab, then raises SessionChanged and FocusChanged.
- Split remaining-tab close holds pane SessionChanged and PageChanged until that sequence finishes.
- Last-tab split close, unsplit, and window close are unchanged.
