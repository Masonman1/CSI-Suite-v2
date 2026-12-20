Success: Make Rectangle behave identically to the locked Line tool.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- ExitToIdle is the only Line and Rectangle exit path. After a commit the new stroke stays selected; a later page change, tool switch, Escape, or click outside clears that selection.
- Escape while a Line or Rectangle point is pending cancels only the current pane and stays in that tool. The other split pane keeps its pending stroke.
- SurfaceTool lifecycle, Committed selection, and Cancel stay unchanged for the other tools.
