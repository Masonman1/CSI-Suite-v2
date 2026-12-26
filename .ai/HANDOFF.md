Success: Make the “activate the other pane in a split” sequence local so that the focus change, session switch, and chrome/tool reactions complete without depending on subscription order.
Files: src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Libs/PdfViewer/Surface/ChromeState.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- When the other pane of a split is activated, DocumentPaneLayout sets focus, focuses that pane, then raises SessionChanged and FocusChanged.
- SurfaceHostWindow binds through SessionChanged and does not handle pane Activated.
- Focused-pane page changes raise DocumentPaneLayout.PageChanged; ChromeState and SurfacePropertyBar subscribe to PageChanged. FocusChanged is not raised for pure page changes.
