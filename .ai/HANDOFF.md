Success: Make the “open a document when no split is open” sequence local so that the new tab, focus, session binding, and chrome/tool reactions complete without depending on subscription order.
Files: src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- DocumentPaneLayout.OpenDocumentAsync holds pane SessionChanged and PageChanged, selects the focused pane, waits for Ready, finishes any undisplayed session, then raises SessionChanged and FocusChanged.
- Opening with or without a split uses that same sequence.
- SurfaceHostWindow, ToolAttacher, SurfacePropertyBar, and ChromeState observe the finished session, focus, property bar, and tool attachment.
