Success: SurfaceReaction is deleted. Its remaining work moves to the owners that already exist, and ChromeState.Apply has one trigger.
Files: src/Libs/PdfViewer/Surface/ToolStripHighlight.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/ToolAttacher.cs, src/Libs/PdfViewer/Surface/ToolSwitch.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceReaction.cs, src/Libs/PdfViewer.Tests/ToolSwitchTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- SurfacePropertyBar listens to ToolSwitch.Switched and ExitedToIdle and calls Show itself. It also refreshes from layout focus, split, and pane selection.
- ToolStripHighlight marks the active tool button from the same ToolSwitch events. SurfacePropertyBar clears the fault on Switched.
- ChromeState.Apply runs from layout SplitChanged and FocusChanged. DocumentPaneLayout raises FocusChanged when the focused page changes.
