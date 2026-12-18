Success: Every navigation-toolbar button does its old job.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/TextSelection.cs, src/Libs/PdfViewer/Surface/ViewHistory.cs
Deviation: none
Notes for next session:
- Pan is hand mode and writes PageSurface.Transform only. Select text uses PageFragments and Ctrl+C copies it. The zoom tool fits the dragged rect; wheel zoom is unchanged.
- A view is page + zoom + pan. Previous and next view walk that history on the active pane. One full page fits the page and leaves continuous scroll. A page renders when a pane first shows it.
- Split opens a second PageSurface pane of the same document; unsplit closes it. This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
