Success: Make the tool-switch and exit-to-idle sequences local so that no subscription order is required and the dual _idle flags disappear.
Files: src/Libs/PdfViewer.Tests/ToolSwitchTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/ToolAttacher.cs, src/Libs/PdfViewer/Surface/ToolStripHighlight.cs, src/Libs/PdfViewer/Surface/ToolSwitch.cs, src/Libs/PdfViewer/Surface/ToolSwitchSnapshot.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- ToolSwitch.ExitToIdle finishes commit, cancel, stop, selection, release, and ApplyInteraction before it raises ExitedToIdle.
- Idle is derived from Active is null; ToolSwitchSnapshot.Idle is true when Active is null.
- SurfacePropertyBar.OnExitedToIdle shows snapshot.Active and does not read ToolSwitch.Active live.
