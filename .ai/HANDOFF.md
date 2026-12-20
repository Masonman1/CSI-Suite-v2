Success: Fix the Typewriter exit and focus gaps.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/TypewriterTool.cs
Deviation: none
Notes for next session:
- Tool switch, page change, and other ExitToIdle page controls commit the open Typewriter draft first. Empty or whitespace-only text is discarded.
- Clicking the other split pane commits the open Typewriter draft and closes the editor on the original pane.
- Same-page click-to-new-insertion, Enter newline, and Escape commit-and-select are unchanged.
