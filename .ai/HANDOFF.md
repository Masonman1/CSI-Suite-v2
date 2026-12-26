Success: Make the “toggle single-page / continuous” sequence local so that the view-mode change, page re-render, and chrome reactions complete without depending on subscription order.
Files: src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- DocumentPane.ToggleMode holds PageChanged, applies the mode, waits for Ready, focuses the finished view, then raises PageChanged.
- DocumentPaneLayout.ToggleScrollingPages only calls ToggleMode.
- ChromeState and SurfacePropertyBar still observe layout PageChanged after the finished view mode.
