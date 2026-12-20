Success: Collapse the Line exit path into the single host owner and close the selection and split-view gaps.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- ExitToIdle is the only Line exit path. After a Line commit the new line stays selected; a later page change, tool switch, Escape, or click outside clears that selection.
- Escape while a Line point is pending cancels only the current pane and stays in the Line tool. The other split pane keeps its pending stroke.
- ReleaseLineTool is gone. SurfaceTool lifecycle, Committed selection, and Cancel stay unchanged for the other tools.
