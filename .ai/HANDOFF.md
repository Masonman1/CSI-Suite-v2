Success: Pan and zoom gestures write the current view into DocumentViewStates for the page being shown. Split panes share the same document store so a page keeps its zoom and center no matter which pane last touched it. ApplyView continues to restore or initialize extents-centered. No change to markup tools, property bars, selection range, or markup persistence. Visible behavior of every other surface element must remain identical to the current rewrite/viewer-surface state.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App.Tests/ViewStateHostTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- Pan and zoom write the shown page’s scale and center into DocumentViewStates.
- Split panes restore from that shared store through ApplyView. Pane-local view memory is gone.
- ApplyView still restores a saved state or fits extents, centers the page, and writes that state back.
