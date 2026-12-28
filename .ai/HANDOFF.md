Success: Skip ExitToIdle when the tool is already idle and nothing is selected or being edited.
Files: src/Apps/Playground.App.Tests/IdleNavigationHostTests.cs, src/Libs/PdfViewer.Tests/ToolSwitchTests.cs, src/Libs/PdfViewer/Surface/ToolSwitch.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- ExitToIdle returns immediately when _active is null and no shown page is selected or being edited.
- SwitchAsync from idle no longer raises ExitedToIdle; a real exit from an active tool still does.
- Next and previous while idle with a kept selection still run the full idle sequence and clear that selection.
