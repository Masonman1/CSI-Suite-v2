Success: Implement the locked Callout behavior.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/CalloutTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs
Deviation: none
Notes for next session:
- Second click places a default-size callout; drag during creation does not size the box.
- Escape and click-outside commit through ExitToIdle and keep the callout selected.
- Empty or whitespace-only Callout text is discarded.
