Success: Zooming a shown page updates the existing transform only. The rendered DrawingGroup stays in place, no bitmap cache is built, and the UI stays responsive.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs
Deviation: none
Notes for next session:
- Wheel zoom, Zoom in, Zoom out, and Fit width only update the SurfacePageView / PageSurface transform.
- Page content remains the already-rendered DrawingGroup. BitmapCache is not created or updated on show or zoom.
- This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
