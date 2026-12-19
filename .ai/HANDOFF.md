Success: Remove the CAD button and spinner. If the current page has not finished its vector render within 1 second, display a 150 DPI bitmap of that page instead.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/BitmapDpi.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RenderModeBar.xaml, src/Libs/PdfViewer/Surface/RenderModeBar.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- The CAD button, mode bar, and DPI spinner are gone. A page that misses the 1 second vector budget shows a PDFium bitmap at 150 DPI and drops the vector drawing from Content.
- Letter and other fast pages stay on the vector DrawingGroup. Pan and zoom on a bitmap page change the transform only.
- This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
