Success: Make the “open a second document while a split is already open” sequence local so that the new tab, focus change, session finish of any displaced tab, and chrome/tool reactions complete without depending on subscription order.
Files: src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- DocumentPaneLayout.OpenDocumentAsync adds the tab; when a split is open it holds pane SessionChanged and PageChanged until Ready and FinishUndisplayed, then raises SessionChanged and FocusChanged.
- DocumentOpenSave no longer calls AddTab; the layout copies the new tab onto both panes and binds only the focused pane.
- Unsplit open, tab activation, and window close are unchanged.
