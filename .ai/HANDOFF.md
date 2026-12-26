Success: Make the “fit width / one full page” sequence local so that the zoom/fit change, page re-render, and chrome reactions complete without depending on subscription order.
Files: src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- DocumentPane.FitWidth and ShowOneFullPage hold PageChanged, apply the fit, wait for Ready, then raise PageChanged.
- DocumentPaneLayout.FitWidth and ShowOneFullPage only call the pane.
- ChromeState and SurfacePropertyBar still observe layout PageChanged after the finished fit.
