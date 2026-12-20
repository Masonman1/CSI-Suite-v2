Success: Remove the remaining dual commit path and the dead code in the stroke lifecycle.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/CalloutTool.cs, src/Libs/PdfViewer/Surface/ISurfaceTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceTool.cs
Deviation: none
Notes for next session:
- PageSurface uses only Committed for post-commit selection and text-edit start. SurfaceTool and CalloutTool raise that event.
- Drag-only and click-or-drag creation, Cancel on exit paths, and selection-after-commit are unchanged. SurfaceTool dropped the unused pressed flag with the unreachable guards.
- This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
