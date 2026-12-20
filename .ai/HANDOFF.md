Success: Collapse the duplicated preview drawing and the repeated preview-clear blocks into the single stroke lifecycle owner.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/CalloutTool.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/LineTool.cs, src/Libs/PdfViewer/Surface/MarkupMove.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RectangleTool.cs, src/Libs/PdfViewer/Surface/SurfaceTool.cs, src/Libs/PdfViewer/Surface/TextBoxTool.cs, src/Libs/PdfViewer/Surface/TypewriterTool.cs
Deviation: none
Notes for next session:
- SurfaceTool owns preview open, draw, and clear. LineTool, RectangleTool, TextBoxTool, and TypewriterTool supply markup through Create.
- SurfaceTool.ClearPreview is the single clear helper. CalloutTool, HighlightTool, PageSurface, and MarkupMove call it.
- This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
