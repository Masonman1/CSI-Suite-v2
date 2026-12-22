Success: Add a splitter between the page-navigation panel and the page area. When split view is active, add a splitter between the two page panes. Both splitters remember their position. No change to pointer routing, view-state ownership, markup tools, or selection range. Visible behavior of every other surface element must remain identical to the current rewrite/viewer-surface state.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SplitterHostTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/SplitterPositionsTests.cs, src/Libs/PdfViewer/Surface/DocumentSplitLayout.cs, src/Libs/PdfViewer/Surface/PaneSplitterLayout.cs, src/Libs/PdfViewer/Surface/SplitterPositions.cs, src/Libs/PdfViewer/Surface/SplitterPositionsSave.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- PaneSplitter sits between the navigation panel and DocumentGrid; hiding the panel still collapses that splitter and restores the remembered pane width on show.
- Split view inserts a GridSplitter between the two DocumentGrid panes; unsplit removes it. SplitterPositions stores PaneWidth and SplitRatio through UIPersistence.
- Pointer routing, DocumentViewStates, markup tools, and selection range are unchanged.
