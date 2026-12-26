Success: DocumentPaneLayout no longer relays pane events it does not own
Files: src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceReaction.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- SurfaceHostWindow watches pane Report, Activated, and PageChanged. SurfaceReaction watches pane Attach, SelectionChanged, DrawCaptureLost, and EditorEscape.
- DocumentPaneLayout raises PaneOpened before a split pane shows and PaneClosed when a pane is released. PublishOpened announces the primary pane after subscribers exist.
- DocumentPaneLayout still raises SessionChanged and TabClosed for session lifetime.
