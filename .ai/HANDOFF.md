Success: A mode toggle and scale spinner change only the render scale of the current page.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/CadRenderScale.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RenderModeBar.xaml, src/Libs/PdfViewer/Surface/RenderModeBar.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- LTR renders the current page at DipScale. CAD renders it at the spinner value and keeps the DipScale page size.
- Switching mode or changing the spinner re-renders only the shown page through DocumentSession. Other cached pages stay until they are shown.
- This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
