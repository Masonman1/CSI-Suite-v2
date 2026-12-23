Success: Replace the pages-panel show/hide toggle with a WPF Expander.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SplitterHostTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- SidePane is hosted in PaneExpander; IsExpanded is the only show/hide path, and the built-in header chevron toggles it.
- The header label is Hide when expanded and Pages when collapsed; View → Pages still toggles the same Expander.
- Collapsing captures the pane splitter width and expanding restores it; closing while collapsed still saves that width.
