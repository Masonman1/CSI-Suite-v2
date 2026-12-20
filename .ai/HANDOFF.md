Success: Implement the locked Stamp behavior with resize and rotate.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HandleDrag.cs, src/Libs/PdfViewer/Surface/StampMarkup.cs, src/Libs/PdfViewer/Surface/StampTool.cs, src/Libs/PdfViewer/Surface/SurfaceHandle.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/SurfaceRotation.cs
Deviation: none
Notes for next session:
- StampTool shows a live preview only when a source is loaded; click places the stamp and the host keeps it selected through ExitToIdle.
- SurfaceRotation owns rotate, unrotate, angle, and rotated resize; HandleDrag applies stamp corner resize and rotate-handle drag.
- Stamp hit-testing includes corner squares and the rotate handle; rotation is saved with the stamp bounds.
