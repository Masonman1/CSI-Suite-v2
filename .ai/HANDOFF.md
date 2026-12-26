Success: A small reaction type owns the responses to tool and layout events
Files: src/Libs/PdfViewer/Surface/SurfaceReaction.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Apps/Playground.App.Tests/BackgroundTaskFaultTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- SurfaceReaction listens to ToolSwitch.Switched and ExitedToIdle, and to layout Attach, SelectionChanged, DrawCaptureLost, and EditorEscape.
- SurfaceHostWindow constructs SurfaceReaction, calls Subscribe, and owns the window shell and the Fault surface.
- BackgroundTaskFaultTests invokes AttachShown on SurfaceReaction.
