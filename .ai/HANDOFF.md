Success: CAD mode must actually reduce the drawing that is displayed.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs
Deviation: none
Notes for next session:
- LTR still renders the current page at DipScale. CAD renders at the spinner value and shows that drawing without a scale-up transform.
- Switching mode or changing the spinner re-renders only the shown page through DocumentSession. The CAD page is smaller than the LTR page.
- This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
