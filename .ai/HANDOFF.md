Success: Implement the locked Typewriter behavior.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/SurfaceTextEditor.cs, src/Libs/PdfViewer/Surface/TextEditAdorner.cs, src/Libs/PdfViewer/Surface/TypewriterTool.cs
Deviation: none
Notes for next session:
- A Typewriter click opens a draft in-place editor; the markup is added and Committed only after a non-empty commit.
- Enter inserts a newline. Escape commits, exits through ExitToIdle, and keeps the committed text selected so property changes update it.
- Clicking another tool or page control cancels the open editor, clears selection, and exits through ExitToIdle. Empty text is discarded.
