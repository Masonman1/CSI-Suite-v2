Success: ToolSwitch pushes a small read-only snapshot on Switched and ExitedToIdle
Files: src/Libs/PdfViewer/Surface/ToolSwitchSnapshot.cs, src/Libs/PdfViewer/Surface/ToolSwitch.cs, src/Libs/PdfViewer/Surface/SurfaceReaction.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer.Tests/ToolSwitchTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- Switched and ExitedToIdle carry Kind, Active, and Switching from ToolSwitch.
- SurfaceReaction and SurfacePropertyBar use the event snapshot. Live ToolSwitch reads remain for attach, selection, persist, stamp loads, and host idle/property refresh.
- ToolSwitch remains the only writer of tool state.
