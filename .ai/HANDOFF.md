Success: ToolAttacher owns markup attachment. SurfaceReaction no longer does.
Files: src/Libs/PdfViewer/Surface/ToolAttacher.cs, src/Libs/PdfViewer/Surface/SurfaceReaction.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Apps/Playground.App.Tests/BackgroundTaskFaultTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- ToolAttacher owns AttachTool, AttachShown, AttachBandAsync, pane.Attach, and the stale-tool checks.
- SurfaceReaction calls ToolAttacher.AttachTool after ApplyInteraction, and ToolAttacher.EnterIdle when leaving a tool.
- ToolAttacher listens to ToolSwitch.Switched and ExitedToIdle. It does not use buttons, property bars, or enabled flags.
