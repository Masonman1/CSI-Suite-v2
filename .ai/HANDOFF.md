Success: ChromeState owns page-view and split enabled flags, and DocumentPaneLayout closes an empty split.
Files: src/Libs/PdfViewer/Surface/ChromeState.cs, src/Libs/PdfViewer/Surface/ChromeNavigationSync.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceReaction.cs, src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- ChromeState.Apply(hasSession, isSplit) is the only writer of OneFullPage, ScrollingPages, FitWidth, SplitVertical, SplitHorizontal, Unsplit, and navigation enabled flags.
- When a pane loses its last tab, DocumentPaneLayout closes the split and raises SplitChanged and FocusChanged.
- Unsplit is enabled only when a session is focused and the layout is split.
