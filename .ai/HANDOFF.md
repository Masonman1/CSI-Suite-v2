Success: Implement the locked Line tool behavior on the existing stroke lifecycle owner.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/LineMarkup.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- SurfaceTool still owns click-click, click-drag, preview, and near-zero discard. LineMarkup.HitTest includes the endpoint handles.
- After a Line commit the host stops the Line tool and keeps the new line selected so property-bar edits apply to that line.
- Escape while a Line point is pending cancels that point and stays in the Line tool. Escape with the line selected, or a click outside the line and its handles, returns to fully idle.
