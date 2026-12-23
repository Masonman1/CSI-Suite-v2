Success: Replace the pages-panel show/hide toggle with a WPF Expander.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SplitterHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- PaneExpander uses ExpandDirection Left; HeaderSite is the right-edge strip and holds only the chevron.
- Expanded chevron points left; collapsed chevron points right; collapsed state keeps only that strip visible.
- View → Pages toggles PaneExpander.IsExpanded; splitter width persistence is unchanged.
