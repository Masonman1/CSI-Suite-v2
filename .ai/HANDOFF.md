Success: On app start the Select tool is active and the current page is zoomed to extents, centered in the window. No change to markup tools, property bars, or persistence. Visible behavior after the initial view must remain identical to the current rewrite/viewer-surface state.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App.Tests/MainWindowSurfaceTests.cs, src/Apps/Playground.App.Tests/PropertyBarVisualTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- OnLoaded switches to Select. OpenDocumentAsync fits the current page through DocumentPane.ShowFitted and collapses view history to that fitted state.
- Select has no property bar. Markup tools, property bars, and persistence stay the same after the initial view.
- Host tests convert page-space pointer coordinates through the SurfacePageView camera because the page starts fitted rather than at zoom 1.
