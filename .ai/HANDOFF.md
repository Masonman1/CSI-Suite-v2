Success: Cross-mode history restore switches the visible surface
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs
Deviation: none
Notes for next session:
- Restore switches to the history entry mode before SetPosition applies the restored view.
- ShowSinglePageSurface hides continuous and shows the single-page surface; EnterContinuousAsync is the reverse.
- SetPosition remains the only live-position writer.
