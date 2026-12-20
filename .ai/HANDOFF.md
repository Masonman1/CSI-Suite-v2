Success: Add the Arrow tool and make it behave identically to the locked Line tool.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App.Tests/MainWindowSurfaceTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/ArrowMarkup.cs, src/Libs/PdfViewer/Surface/ArrowTool.cs, src/Libs/PdfViewer/Surface/CalloutMarkup.cs, src/Libs/PdfViewer/Surface/SurfaceArrow.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs, src/Libs/PdfViewer/Surface/SurfaceToolKind.cs
Deviation: none
Notes for next session:
- ExitToIdle is the only Line, Arrow, and Rectangle exit path. After a commit the new stroke stays selected; a later page change, tool switch, Escape, or click outside clears that selection.
- Escape while a Line, Arrow, or Rectangle point is pending cancels only the current pane and stays in that tool. The other split pane keeps its pending stroke.
- SurfaceArrow owns arrowhead drawing for ArrowMarkup and CalloutMarkup leaders.
