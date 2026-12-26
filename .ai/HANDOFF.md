Success: Make the “change a property-bar value (color, thickness, font) on the active tool” sequence local so that the value update, tool re-application, and chrome reactions complete without depending on subscription order.
Files: src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Libs/PdfViewer.Tests/ToolSwitchTests.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/ToolSwitch.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- After a property-bar persist, ToolSwitch.CompletePropertyChange re-applies the active tool when the page is idle of edit, pending stroke, and selection, then raises Applied.
- SurfacePropertyBar.CommitPersist calls CompletePropertyChange; OnFinishedTool shows the bar from the Applied or ExitedToIdle snapshot.
- ToolAttacher and ChromeState still observe finished tool and layout state; they do not need to run before each other after a property change.
