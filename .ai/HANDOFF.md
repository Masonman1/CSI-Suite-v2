Success: Restore a baseline highlighter.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HighlightBand.cs, src/Libs/PdfViewer/Surface/HighlightTool.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- Highlight bands use the intersecting PageFragment.Bounds as-is.
- SurfacePageView still draws highlight bands, then page text, then other markups.
- A committed highlight exits through ExitToIdle and clears selection. Near-zero or empty drags leave the Highlight tool active.
