Success: ToolSwitch owns the active tool
Files: src/Libs/PdfViewer/Surface/ToolSwitch.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- ToolSwitch is the only writer of the current tool.
- SurfaceHostWindow reads ToolSwitch.Active and calls Release when exiting to idle.
- Selecting a tool still attaches it and detaches the previous one; a late stamp load is still discarded after a tool switch.
