Success: ToolSwitch owns the active tool and raises events instead of taking callbacks
Files: src/Libs/PdfViewer/Surface/ToolSwitch.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer.Tests/ToolSwitchTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- ToolSwitch raises ExitedToIdle, then Switched; SurfaceHostWindow listens and keeps the previous idle and apply reactions.
- SwitchAsync still waits for the persist task passed by the caller; ToolSwitch no longer takes persisting, exitToIdle, or apply callbacks.
- Text and zoom mode handling is unchanged.
