Success: Tool switching moves out of SurfaceHostWindow
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/ToolSwitch.cs
Deviation: none
Notes for next session:
- ToolSwitch owns the current tool kind, the switch task, and the decision to attach the selected tool to the focused page.
- SurfaceHostWindow calls ToolSwitch and no longer keeps _kind, _switching, or SwitchToolAsync.
- Selecting a tool still attaches that tool and detaches the previous one; switching tools while a stamp is loading still discards the late stamp result; failures still appear in the existing fault boundary.
