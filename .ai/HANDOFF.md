Success: Skip switching to the tool that is already active.
Files: src/Apps/Playground.App.Tests/ActiveToolButtonHostTests.cs, src/Libs/PdfViewer.Tests/ToolSwitchTests.cs, src/Libs/PdfViewer/Surface/ToolSwitch.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- SwitchAsync returns immediately when _active is not null, _kind matches the request, and _switching is completed.
- SwitchAfterAsync returns after the previous switch when that kind is already active, without exiting to idle or reloading defaults.
- A matching kind while idle still runs the full switch so startup, DocumentOpenSave, and re-click after ExitToIdle still activate the tool.
