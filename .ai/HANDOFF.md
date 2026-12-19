Success: If the current page has not finished its vector render within 2 seconds, display a bitmap of that page.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/BitmapDpi.cs, src/Libs/PdfViewer/Surface/CadRenderScale.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageBitmap.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RenderModeBar.xaml, src/Libs/PdfViewer/Surface/RenderModeBar.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- Letter and other fast pages stay on the vector DrawingGroup. A page that misses the 2 second budget, or CAD override, shows a PDFium bitmap at the spinner DPI and drops the vector drawing from Content.
- The DPI spinner starts at 150, steps by 25, and is visible only while the current page is a bitmap. Pan and zoom on a bitmap page change the transform only.
- This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
