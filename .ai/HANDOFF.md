Success: Collapse the stroke lifecycle to a single owner and close the cancel gaps.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/CalloutTool.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceDragTool.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/SurfaceTool.cs, src/Libs/PdfViewer/Surface/TextBoxTool.cs, src/Libs/PdfViewer/Surface/TypewriterTool.cs
Deviation: none
Notes for next session:
- SurfaceTool is the only stroke lifecycle owner. Text box and typewriter use drag-only mode; Line and Rectangle keep click-or-drag.
- The host starts a tool, stops a tool, and clears selection. Escape, another tool, page controls, page change, and lost capture cancel the active tool and return to idle.
- This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
