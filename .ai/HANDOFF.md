Success: Implement the locked Text Box behavior.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RectangleTool.cs, src/Libs/PdfViewer/Surface/SurfaceHandle.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/SurfaceTextEditor.cs, src/Libs/PdfViewer/Surface/TextBoxTool.cs, src/Libs/PdfViewer/Surface/TextEditAdorner.cs
Deviation: none
Notes for next session:
- Text Box stays a thin SurfaceTool. Near-zero drag is discarded and the tool stays active.
- A successful box commit exits the tool, selects the box, and opens SurfaceTextEditor. Enter inserts a newline.
- Escape, click outside, tool switch, and page controls commit through ExitToIdle. Empty text discards the box.
