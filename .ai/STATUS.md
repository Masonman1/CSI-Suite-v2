Last completed: Opening a PDF, turning pages, scrolling, and producing thumbnails keep the UI responsive. Page renders run off the UI thread and obsolete renders are abandoned.
Next allowed: stay on rewrite/viewer-surface for the next packet; do not merge.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/StaScheduler.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs
Deviation: none
