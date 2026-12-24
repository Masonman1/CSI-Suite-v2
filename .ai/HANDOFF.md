Success: Splitter and pane layout move out of SurfaceHostWindow
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- DocumentPaneLayout owns the splitter, the two panes, the focus change, and the decision to show one pane or two.
- SurfaceHostWindow calls DocumentPaneLayout and no longer keeps its own splitter, pane construction, focus tracking, or single-versus-split layout logic.
- Opening the split still shows both panes; closing the split still hides the second pane and keeps the focused document; changing focus still updates the chrome; failures still appear in the existing fault boundary.
