Success: Fix the Text Box selection-clear regression and whitespace handling.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- After idle, page change and tool switch clear a selected Text Box.
- Escape and click-outside still commit through ExitToIdle and keep the box selected.
- Whitespace-only Text Box text is treated as empty and discarded.
