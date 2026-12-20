Success: Make every tool raise Committed so post-commit selection works for all markups.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/ISurfaceTool.cs, src/Libs/PdfViewer/Surface/StampTool.cs, src/Libs/PdfViewer/Surface/SurfacePointerTool.cs
Deviation: none
Notes for next session:
- ISurfaceTool.Committed is required. HighlightTool and StampTool raise it after add and rebuild. CalloutTool and SurfaceTool paths are unchanged.
- SurfacePointerTool provides Committed and never raises it because it does not add a markup.
- This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
